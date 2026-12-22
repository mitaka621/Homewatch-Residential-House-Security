using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Contracts.Models;
using Homewatch.Core.Utilities;
using MapsterMapper;

namespace Homewatch.Core.Services.Devices
{
    public class WaterLeakDetectorConfigurationService : IWaterLeakDetectorConfigurationService
    {
        private readonly IWaterLeakDetectorConfigurationRepository _waterLeakDetectorConfigurationRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IMapper _mapper;

        public WaterLeakDetectorConfigurationService(IWaterLeakDetectorConfigurationRepository waterLeakDetectorConfigurationRepository, IDeviceRepository deviceRepository, IMapper mapper)
        {
            _waterLeakDetectorConfigurationRepository = waterLeakDetectorConfigurationRepository;
            _deviceRepository = deviceRepository;
            _mapper = mapper;
        }

        public async Task<bool> UpdateConfigurationAsync(WaterLeakConfigurationModel model)
        {
            if (!MiscUtilities.ValidateModel(model))
            {
                return false;
            }

            var deviceNameUpdate = await _deviceRepository.SetDeviceNameAsync(model.DeviceId, model.DeviceName);

            var configurationUpdate = await _waterLeakDetectorConfigurationRepository.UpdateConfigurationAsync(model.DeviceId, _mapper.Map<WaterLeakConfigurationDto>(model));

            return deviceNameUpdate && configurationUpdate;
        }

        public async Task<WaterLeakConfigurationModel> GetWaterLeakConfigurationAsync(Guid deviceId)
        {
            var configurationDto = await _waterLeakDetectorConfigurationRepository.GetWaterLeakConfigurationAsync(deviceId);

            return _mapper.Map<WaterLeakConfigurationDto?, WaterLeakConfigurationModel?>(configurationDto) ?? new WaterLeakConfigurationModel()
            {
                DeviceId = deviceId,
            };
        }
    }
}
