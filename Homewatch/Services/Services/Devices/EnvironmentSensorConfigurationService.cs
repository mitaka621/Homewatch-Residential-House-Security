using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Models;
using Homewatch.Core.Utilities;
using MapsterMapper;

namespace Homewatch.Core.Services.Devices
{
    public class EnvironmentSensorConfigurationService : IEnvironmentSensorConfigurationService
    {
        private readonly IEnvironmentSensorConfigurationRepository _environmentSensorConfigurationRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IMapper _mapper;

        public EnvironmentSensorConfigurationService(IEnvironmentSensorConfigurationRepository environmentSensorConfigurationRepository, IDeviceRepository deviceRepository, IMapper mapper)
        {
            _environmentSensorConfigurationRepository = environmentSensorConfigurationRepository;
            _deviceRepository = deviceRepository;
            _mapper = mapper;
        }

        public async Task<bool> UpdateConfigurationAsync(EnvironmentSensorConfigurationModel model)
        {
            if (!MiscUtilities.ValidateModel(model))
            {
                return false;
            }

            var isNameUpdated = await _deviceRepository.SetDeviceNameAsync(model.DeviceId, model.DeviceName);

            var isConfigurationUpdated = await _environmentSensorConfigurationRepository.UpdateConfigurationAsync(model.DeviceId, _mapper.Map<EnvironmentSensorConfigurationDto>(model));

            return isNameUpdated && isConfigurationUpdated;
        }

        public async Task<EnvironmentSensorConfigurationModel> GetEnvironmentSensorConfigurationAsync(Guid deviceId)
        {
            var configuration = await _environmentSensorConfigurationRepository.GetEnvironmentSensorConfigurationAsync(deviceId);

            return configuration == null
                ? new EnvironmentSensorConfigurationModel() { DeviceId = deviceId }
                : _mapper.Map<EnvironmentSensorConfigurationModel>(configuration);
        }
    }
}
