using Homewatch.Contracts.Dtos.VentFanDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IVentFanGroupControlService
    {
        event Action? OnGroupsChanged;

        Task HandleReportAsync(VentFanPayloadDto report);

        Task<bool> ChangeGroupsAsync(Func<Task<bool>> change);

        Task<bool> SyncRunningStateAsync(Guid fanId);
    }
}
