using Homewatch.Contracts.Dtos.AutomationDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IAutomationService
    {
        event Action<Guid>? OnAutomationChanged;

        event Action<Guid>? OnRunChanged;

        int MaximumActionCount { get; }

        Task<DeviceAutomationDto?> GetAutomationAsync(Guid deviceId);

        AutomationRunDto? GetRun(Guid deviceId, AutomationEvent automationEvent);

        Task<bool> SetEnabledAsync(Guid deviceId, bool isEnabled);

        Task<bool> AddActionAsync(Guid deviceId, AutomationEvent automationEvent, Guid targetDeviceId, AutomationActionType actionType);

        Task<bool> RemoveActionAsync(Guid deviceId, Guid actionId);

        Task<bool> MoveActionAsync(Guid deviceId, Guid actionId, bool isUp);

        Task<bool> TriggerAsync(Guid deviceId, AutomationEvent automationEvent);
    }
}
