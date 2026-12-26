using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.TelemetryDtos;

namespace Homewatch.Core.Services.Telemetry
{
    public class CameraTelemetryQueryService : ICameraTelemetryQueryService
    {
        private readonly ICameraTelemetryRepository _cameraTelemetryRepository;

        public CameraTelemetryQueryService(ICameraTelemetryRepository cameraTelemetryRepository)
        {
            _cameraTelemetryRepository = cameraTelemetryRepository;
        }

        public Task<CameraTelemetryAveragesDto> GetAveragesAsync(Guid cameraId, DateTime startUtc, DateTime endUtc)
        {
            return _cameraTelemetryRepository.GetAveragesAsync(cameraId, startUtc, endUtc);
        }

        public IAsyncEnumerable<CameraTelemetrySampleDto> GetHistoryAsync(Guid cameraId, DateTime startUtc, DateTime endUtc)
        {
            return _cameraTelemetryRepository.GetHistoryAsync(cameraId, startUtc, endUtc);
        }
    }
}
