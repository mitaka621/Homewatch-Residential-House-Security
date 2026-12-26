using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IWaterLeakTelemetryRepository
    {
        Task<bool> SavePayloadAsync(WaterLeakDetectorPayloadDto waterLeakDetectorPayload);

        Task<WaterLeakDetectorPayloadDto?> GetLatestTelemetryForDetectorAsync(Guid deviceId);

        Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
