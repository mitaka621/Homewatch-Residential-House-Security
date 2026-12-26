using Homewatch.Contracts.Dtos.TelemetryDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface ICameraTelemetryQueryService
    {
        Task<CameraTelemetryAveragesDto> GetAveragesAsync(Guid cameraId, DateTime startUtc, DateTime endUtc);

        IAsyncEnumerable<CameraTelemetrySampleDto> GetHistoryAsync(Guid cameraId, DateTime startUtc, DateTime endUtc);
    }
}
