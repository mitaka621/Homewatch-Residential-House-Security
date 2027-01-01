using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IVentFanTelemetryRepository
    {
        Task<bool> SaveTelemetryAsync(VentFanPayloadDto payload);

        Task<List<VentFanPayloadDto>> GetLatestTelemetryAsync(Guid deviceId, int count);

        Task<List<VentFanPayloadDto>> GetLatestTelemetryForDoorStateAsync(Guid deviceId, VentDoorState doorState, DateTime beforeUtc, int count);

        IAsyncEnumerable<VentFanPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
