using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IWaterLeakDetectorConfigurationService
    {
        Task<bool> UpdateConfigurationAsync(WaterLeakConfigurationModel model);

        Task<WaterLeakConfigurationModel> GetWaterLeakConfigurationAsync(Guid deviceId);
    }
}
