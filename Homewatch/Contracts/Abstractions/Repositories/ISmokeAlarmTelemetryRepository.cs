using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface ISmokeAlarmTelemetryRepository
    {
        Task<bool> SavePayloadAsync(SmokeAlarmDetectorPayloadDto smokeAlarmDetectorPayload);

        Task<SmokeAlarmDetectorPayloadDto?> GetLatestTelemetryForDetectorAsync(Guid deviceId);

        Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);

        Task AddEventAsync(SmokeAlarmEventDto newEvent);

        Task<List<SmokeAlarmEventDto>> GetEventsAsync(int skip, int count);

        Task<int> GetEventCountAsync();

        Task<DateTime?> GetLatestEventTimeAsync(Guid deviceId, SmokeAlarmEventType eventType);
    }
}
