using Homewatch.Contracts.Abstractions.UnitOfWork;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IEnvironmentSensorConfigurationRepository
    {
        Task AddDefaultEnvironmentSensorConfigurationToDeviceAsync(Guid deviceId, IUnitOfWork? uow = null);

        Task<bool> UpdateConfigurationAsync(Guid deviceId, EnvironmentSensorConfigurationDto configuration);

        Task<EnvironmentSensorConfigurationDto?> GetEnvironmentSensorConfigurationAsync(Guid deviceId);
    }
}
