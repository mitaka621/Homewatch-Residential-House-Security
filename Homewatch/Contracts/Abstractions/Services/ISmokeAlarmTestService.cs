using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface ISmokeAlarmTestService
    {
        event Action? OnTestChanged;

        SmokeAlarmTestDto? LatestTest { get; }

        Task<bool> StartTestAsync(string userName);

        Task StopTestAsync(string userName);

        Task<bool> TryPassAsync(Guid deviceId);

        Task<SmokeAlarmTestInterval> GetTestIntervalAsync();

        Task<bool> SetTestIntervalAsync(SmokeAlarmTestInterval testInterval);
    }
}
