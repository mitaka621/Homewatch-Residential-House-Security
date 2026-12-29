using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Models;
using Homewatch.Core.Utilities;

namespace Homewatch.Core.Services.Devices
{
    public class VentFanConfigurationService : IVentFanConfigurationService
    {
        private readonly IDeviceRepository _deviceRepository;
        private readonly IVentFanConfigurationRepository _ventFanConfigurationRepository;

        public VentFanConfigurationService(IDeviceRepository deviceRepository, IVentFanConfigurationRepository ventFanConfigurationRepository)
        {
            _deviceRepository = deviceRepository;
            _ventFanConfigurationRepository = ventFanConfigurationRepository;
        }

        public async Task<bool> UpdateConfigurationAsync(VentFanConfigurationModel model)
        {
            if (!MiscUtilities.ValidateModel(model) || !await _deviceRepository.SetDeviceNameAsync(model.DeviceId, model.DeviceName))
            {
                return false;
            }

            await _ventFanConfigurationRepository.SetFanTypeAsync(model.DeviceId, model.FanType);

            return true;
        }

        public async Task<VentFanConfigurationModel> GetVentFanConfigurationAsync(Guid deviceId)
        {
            return new VentFanConfigurationModel
            {
                DeviceId = deviceId,
                DeviceName = await _deviceRepository.GetDeviceNameAsync(deviceId) ?? string.Empty,
                FanType = await _ventFanConfigurationRepository.GetFanTypeAsync(deviceId)
            };
        }
    }
}
