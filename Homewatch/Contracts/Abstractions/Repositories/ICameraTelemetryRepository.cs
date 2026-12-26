using Homewatch.Contracts.Dtos.TelemetryDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface ICameraTelemetryRepository
    {
        Task<CameraTelemetryAveragesDto> GetAveragesAsync(Guid cameraId, DateTime startUtc, DateTime endUtc);

        IAsyncEnumerable<CameraTelemetrySampleDto> GetHistoryAsync(Guid cameraId, DateTime startUtc, DateTime endUtc);
    }
}
