using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IWaterLeakDetectorRepository
    {
        Task<List<WaterLeakDetectorDto>> GetAllWaterLeakDetectorsWithTypeAndLatestTelemetryAsync(DeviceFilterModel filterModel);
    }
}
