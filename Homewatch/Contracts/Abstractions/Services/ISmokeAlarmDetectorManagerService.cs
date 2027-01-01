using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface ISmokeAlarmDetectorManagerService
    {
        public event Action<SmokeAlarmDetectorPayloadDto>? OnNewTelemetryAdded;

        public event Action? OnEventAdded;

        Task IngestAsync(SmokeAlarmDetectorPayloadDto payload, SmokeAlarmConfigurationDto config);

        Task<List<SmokeAlarmOverviewDto>> GetOverviewsAsync();

        Task<SmokeAlarmDetectorPayloadDto?> GetLatestTelemetryAsync(Guid deviceId);

        Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);

        Task<List<SmokeAlarmEventDto>> GetEventsAsync(int skip, int count);

        Task<int> GetEventCountAsync();
    }
}
