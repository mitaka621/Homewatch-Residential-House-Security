using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Core.LoggerProviders.DatabaseLogger;
using Homewatch.Core.LoggerProviders.NotificationLogger;
using Homewatch.Core.Utilities;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace Homewatch.Core.BackgroundServices
{
    public class LoggerNotificationWriterService : BackgroundService
    {
        private const int _maximumNameLength = 200;
        private const int _maximumDescriptionLength = 1000;
        private static readonly TimeSpan _shownPeriod = TimeSpan.FromHours(1);

        private readonly NotificationLogQueue _queue;
        private readonly INotificationsService _notificationsService;
        private readonly ILogger<LoggerNotificationWriterService> _logger;

        public LoggerNotificationWriterService(
            NotificationLogQueue queue,
            INotificationsService notificationsService,
            ILogger<LoggerNotificationWriterService> logger)
        {
            _queue = queue;
            _notificationsService = notificationsService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var logMessage in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    return;
                }

                try
                {
                    await _notificationsService.PushNotificationToUsersInRoleAsync(CreateNotification(logMessage), Roles.Admin);
                }
                catch (OperationCanceledException)
                {
                }
            }
        }

        private CreateNotificationDto CreateNotification(LogMessage logMessage)
        {
            var severity = logMessage.LogLevel == LogLevel.Critical ? "Critical error" : "Error";

            var description = string.IsNullOrWhiteSpace(logMessage.Exception)
                ? logMessage.Message
                : $"{logMessage.Message.TrimEnd('.', ' ')}: {logMessage.Exception}";

            return new CreateNotificationDto
            {
                Name = LogMessageFieldFormatter.Truncate($"{severity} in {LogCategoryUtilities.GetComponentName(logMessage.Category)}", _maximumNameLength),
                Description = LogMessageFieldFormatter.Truncate(description, _maximumDescriptionLength),
                Icon = Icons.Material.Filled.Error,
                IconColor = Color.Error,
                RelativeRedirectUrl = AppRoutes.LogEventsForPeriod(logMessage.TimestampUTC - _shownPeriod, logMessage.TimestampUTC),
                NotificationType = NotificationType.System,
                IsUnique = true
            };
        }
    }
}
