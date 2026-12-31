using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Threading.Channels;

namespace Homewatch.Core.BackgroundServices
{
    public class EmailRetryService : BackgroundService, IEmailRetryQueue
    {
        private static readonly TimeSpan _retryInterval = TimeSpan.FromSeconds(60);

        private readonly Channel<(NotificationDto Notification, List<Guid> UserIds)> _channel = Channel.CreateBounded<(NotificationDto, List<Guid>)>(
            new BoundedChannelOptions(1_000) { FullMode = BoundedChannelFullMode.DropOldest });

        private readonly IServiceProvider _serviceProvider;

        public EmailRetryService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void Enqueue(NotificationDto notification, List<Guid> userIds)
        {
            _channel.Writer.TryWrite((notification, userIds));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var emailNotificationService = _serviceProvider.GetRequiredService<IEmailNotificationService>();

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(_retryInterval, stoppingToken);

                var emails = new List<(NotificationDto Notification, List<Guid> UserIds)>();

                while (_channel.Reader.TryRead(out var email))
                {
                    emails.Add(email);
                }

                foreach (var email in emails)
                {
                    _ = emailNotificationService.SendNotificationAsync(email.Notification, email.UserIds, stoppingToken);
                }
            }
        }
    }
}
