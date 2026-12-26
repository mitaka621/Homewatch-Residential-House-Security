using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface ISmokeAlarmDetectorManagerService
    {
        public event Action<SmokeAlarmDetectorPayloadDto>? OnNewTelemetryAdded;

        Task IngestAsync(SmokeAlarmDetectorPayloadDto payload, SmokeAlarmConfigurationDto config);

        Task<SmokeAlarmDetectorPayloadDto?> GetLatestTelemetryAsync(Guid deviceId);

        Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
