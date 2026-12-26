using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IWaterLeakDetectorManagerService
    {
        public event Action<WaterLeakDetectorPayloadDto>? OnNewTelemetryAdded;

        Task IngestAsync(WaterLeakDetectorPayloadDto payload, WaterLeakConfigurationDto config);

        Task<WaterLeakDetectorPayloadDto?> GetLatestTelemetryAsync(Guid deviceId);

        Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
