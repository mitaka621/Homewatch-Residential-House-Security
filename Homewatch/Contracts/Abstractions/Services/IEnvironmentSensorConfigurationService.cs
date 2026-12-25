using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IEnvironmentSensorConfigurationService
    {
        Task<bool> UpdateConfigurationAsync(EnvironmentSensorConfigurationModel model);

        Task<EnvironmentSensorConfigurationModel> GetEnvironmentSensorConfigurationAsync(Guid deviceId);
    }
}
