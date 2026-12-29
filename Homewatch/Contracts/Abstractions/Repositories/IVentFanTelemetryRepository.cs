using Homewatch.Contracts.Dtos.VentFanDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IVentFanTelemetryRepository
    {
        Task<bool> SaveTelemetryAsync(VentFanPayloadDto payload);

        Task<List<VentFanPayloadDto>> GetLatestTelemetryAsync(Guid deviceId, int count);

        IAsyncEnumerable<VentFanPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
