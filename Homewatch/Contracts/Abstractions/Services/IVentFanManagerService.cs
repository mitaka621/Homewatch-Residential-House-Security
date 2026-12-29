using Homewatch.Contracts.Dtos.VentFanDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IVentFanManagerService
    {
        event Action<VentFanPayloadDto>? OnNewTelemetryAdded;

        Task IngestAsync(VentFanPayloadDto payload);

        Task<List<VentFanPayloadDto>> GetLatestTelemetryAsync(Guid deviceId, int count);

        IAsyncEnumerable<VentFanPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
