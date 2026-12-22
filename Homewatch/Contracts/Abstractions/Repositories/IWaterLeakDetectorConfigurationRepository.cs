using Homewatch.Contracts.Abstractions.UnitOfWork;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IWaterLeakDetectorConfigurationRepository
    {
        Task AddDefaultWaterLeakConfigurationToDeviceAsync(Guid deviceId, IUnitOfWork? uow = null);

        Task<bool> UpdateConfigurationAsync(Guid deviceId, WaterLeakConfigurationDto configuration);

        Task<WaterLeakConfigurationDto?> GetWaterLeakConfigurationAsync(Guid deviceId);
    }
}
