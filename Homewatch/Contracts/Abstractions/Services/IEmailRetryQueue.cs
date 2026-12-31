using Homewatch.Contracts.Dtos.NotificationDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IEmailRetryQueue
    {
        void Enqueue(NotificationDto notification, List<Guid> userIds);
    }
}
