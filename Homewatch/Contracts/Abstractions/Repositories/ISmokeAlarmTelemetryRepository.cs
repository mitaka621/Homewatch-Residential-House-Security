using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface ISmokeAlarmTelemetryRepository
    {
        Task<bool> SavePayloadAsync(SmokeAlarmDetectorPayloadDto smokeAlarmDetectorPayload);

        Task<SmokeAlarmDetectorPayloadDto?> GetLatestTelemetryForDetectorAsync(Guid deviceId);

        Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
