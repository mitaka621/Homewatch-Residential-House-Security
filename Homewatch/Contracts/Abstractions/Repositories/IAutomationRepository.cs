using Homewatch.Contracts.Dtos.AutomationDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IAutomationRepository
    {
        Task<DeviceAutomationDto?> GetAutomationAsync(Guid deviceId);

        Task<bool> SetEnabledAsync(Guid deviceId, bool isEnabled);

        Task<bool> AddActionAsync(Guid deviceId, AutomationEvent automationEvent, Guid targetDeviceId, AutomationActionType actionType, int maximumActionCount);

        Task<bool> RemoveActionAsync(Guid deviceId, Guid actionId);

        Task<bool> MoveActionAsync(Guid deviceId, Guid actionId, bool isUp);
    }
}
