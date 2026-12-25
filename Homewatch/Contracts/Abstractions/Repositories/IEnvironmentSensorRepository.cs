using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IEnvironmentSensorRepository
    {
        Task<List<EnvironmentSensorDto>> GetAllEnvironmentSensorsWithTypeAndLatestTelemetryAsync(DeviceFilterModel filterModel);
    }
}
