using MapsterMapper;
using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Abstractions.UnitOfWork;
using Homewatch.Contracts.Dtos.CameraDtos;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Configuration;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceService : IDeviceService
    {
        private readonly IDeviceRepository _deviceRepository;
        private readonly IMapper _mapper;
        private readonly ICameraFramesManagerService _cameraFramesManagerService;
        private readonly IActiveCameraConnections _activeCameraConnections;
        private readonly IDeviceTypeRepository _deviceTypeRepository;
        private readonly ICameraConfigurationRepository _cameraConfigurationRepository;
        private readonly ActiveDeviceConnections _activeDeviceConnections;
        private readonly ISmokeAlarmDetectorConfigurationRepository _smokeAlarmDetectorConfigurationRepository;
        private readonly ISmokeAlarmTelemetryRepository _smokeAlarmTelemetryRepository;
        private readonly ICameraRepository _cameraRepository;
        private readonly ISmokeAlarmRepository _smokeAlarmRepository;
        private readonly IWaterLeakDetectorConfigurationRepository _waterLeakDetectorConfigurationRepository;
        private readonly IWaterLeakDetectorRepository _waterLeakDetectorRepository;
        private readonly IEnvironmentSensorConfigurationRepository _environmentSensorConfigurationRepository;
        private readonly IEnvironmentSensorRepository _environmentSensorRepository;
        private readonly IVentFanRepository _ventFanRepository;
        private readonly IAlarmService _alarmService;

        public DeviceService(
            IDeviceRepository deviceRepository,
            IMapper mapper,
            IDeviceAuthenticatorService deviceAuthenticatorService,
            IConfiguration configuration,
            ICameraFramesManagerService cameraFramesManagerService,
            IActiveCameraConnections activeCameraConnections,
            IDeviceTypeRepository deviceTypeRepository,
            ICameraConfigurationRepository cameraConfigurationRepository,
            ActiveDeviceConnections activeDeviceConnections,
            ISmokeAlarmDetectorConfigurationRepository smokeAlarmDetectorConfigurationRepository,
            ISmokeAlarmTelemetryRepository smokeAlarmTelemetryRepository,
            ICameraRepository cameraRepository,
            ISmokeAlarmRepository smokeAlarmRepository,
            IWaterLeakDetectorConfigurationRepository waterLeakDetectorConfigurationRepository,
            IWaterLeakDetectorRepository waterLeakDetectorRepository,
            IEnvironmentSensorConfigurationRepository environmentSensorConfigurationRepository,
            IEnvironmentSensorRepository environmentSensorRepository,
            IVentFanRepository ventFanRepository,
            IAlarmService alarmService)
        {
            _deviceRepository = deviceRepository;
            _mapper = mapper;
            _cameraFramesManagerService = cameraFramesManagerService;
            _activeCameraConnections = activeCameraConnections;
            _deviceTypeRepository = deviceTypeRepository;
            _cameraConfigurationRepository = cameraConfigurationRepository;
            _activeDeviceConnections = activeDeviceConnections;
            _smokeAlarmDetectorConfigurationRepository = smokeAlarmDetectorConfigurationRepository;
            _smokeAlarmTelemetryRepository = smokeAlarmTelemetryRepository;
            _cameraRepository = cameraRepository;
            _smokeAlarmRepository = smokeAlarmRepository;
            _waterLeakDetectorConfigurationRepository = waterLeakDetectorConfigurationRepository;
            _waterLeakDetectorRepository = waterLeakDetectorRepository;
            _environmentSensorConfigurationRepository = environmentSensorConfigurationRepository;
            _environmentSensorRepository = environmentSensorRepository;
            _ventFanRepository = ventFanRepository;
            _alarmService = alarmService;
        }


        public async Task<Guid> CreateDeviceAsync(CreateDeviceDto dto, IUnitOfWork? uow = null)
        {
            var deviceCategory = await _deviceTypeRepository.GetDeviceCategoryAsync(dto.DeviceTypeId);

            if (string.IsNullOrEmpty(dto.Name))
            {
                var deviceCount = await _deviceRepository.CountAllDevicesFromCategoryAsync(deviceCategory);
                dto.Name = $"{deviceCategory}_{deviceCount + 1}";
            }

            var deviceId = await _deviceRepository.CreateDeviceAsync(dto, uow);

            switch (deviceCategory)
            {
                case DeviceTypeCategories.Camera:
                    await _cameraConfigurationRepository.AddDefaultCameraConfigurationToDeviceAsync(deviceId, uow);
                    break;
                case DeviceTypeCategories.SmokeAlarm:
                    await _smokeAlarmDetectorConfigurationRepository.AddDefaultSmokeAlarmConfigurationToDeviceAsync(deviceId, uow);
                    break;
                case DeviceTypeCategories.WaterLeak:
                    await _waterLeakDetectorConfigurationRepository.AddDefaultWaterLeakConfigurationToDeviceAsync(deviceId, uow);
                    break;
                case DeviceTypeCategories.EnvironmentSensor:
                    await _environmentSensorConfigurationRepository.AddDefaultEnvironmentSensorConfigurationToDeviceAsync(deviceId, uow);
                    break;
                default:
                    break;
            }

            return deviceId;
        }
        public async Task<bool> UpdateDeviceAsync(UpdateDeviceDto dto, IUnitOfWork? uow = null)
        {
            return await _deviceRepository.UpdateDeviceAsync(dto, uow);
        }

        public async Task<DevicesByTypeDisplayModel> GetAllDevicesByTypeAsync(DeviceFilterModel filterModel)
        {
            if (!MiscUtilities.ValidateModel(filterModel))
                filterModel = new();

            var result = new DevicesByTypeDisplayModel();

            foreach (var category in Enum.GetValues<DeviceTypeCategories>())
            {
                switch (category)
                {
                    case DeviceTypeCategories.Camera:
                        var cameras = await _cameraRepository.GetAllCamerasWithTypeAndConfigurationAsync(filterModel);

                        result.Cameras = cameras.GroupBy(x => x.DeviceType)
                            .ToDictionary(g => _mapper.Map<DeviceTypeDisplayModel>(g.Key!), g => g.Select(x => _mapper.Map<CameraDisplayModel>(x)).ToList());
                        break;
                    case DeviceTypeCategories.SmokeAlarm:
                        var smokeAlarms = await _smokeAlarmRepository.GetAllSmokeAlarmsWithTypeAndLatestTelemetryAsync(filterModel);

                        result.SmokeAlarms = smokeAlarms.GroupBy(x => x.DeviceType)
                            .ToDictionary(g => _mapper.Map<DeviceTypeDisplayModel>(g.Key!), g => g.Select(x => new SmokeAlarmDisplayModel()
                            {
                                BatterySOCPercent = x.LatestTelemetry.BatterySOCPercent,
                                BatteryVoltage = x.LatestTelemetry.BatteryVoltage,
                                BootCount = x.LatestTelemetry.BootCount,
                                CreatedAt = x.CreatedAt,
                                Fingerprint = x.Fingerprint,
                                Id = x.Id,
                                Ipv4Address = x.Ipv4Address,
                                Name = x.Name,
                                LatestCommunicationTime = x.LatestTelemetry.LoggedTimeUTC,
                                PairStatus = x.PairStatus,
                                UpdatedAt = x.UpdatedAt
                            }).ToList());
                        break;
                    case DeviceTypeCategories.WaterLeak:
                        var waterLeakDetectors = await _waterLeakDetectorRepository.GetAllWaterLeakDetectorsWithTypeAndLatestTelemetryAsync(filterModel);

                        result.WaterLeakDetectors = waterLeakDetectors.GroupBy(x => x.DeviceType)
                            .ToDictionary(g => _mapper.Map<DeviceTypeDisplayModel>(g.Key!), g => g.Select(x => new WaterLeakDisplayModel()
                            {
                                BatteryStateOfChargePercent = x.LatestTelemetry.BatteryStateOfChargePercent,
                                BatteryVoltage = x.LatestTelemetry.BatteryVoltage,
                                BootCount = x.LatestTelemetry.BootCount,
                                IsLeakActive = x.LatestTelemetry.IsLeakActive,
                                RopeResistanceKiloohms = x.LatestTelemetry.RopeResistanceKiloohms,
                                RopeSenseMillivolts = x.LatestTelemetry.RopeSenseMillivolts,
                                CreatedAt = x.CreatedAt,
                                Fingerprint = x.Fingerprint,
                                Id = x.Id,
                                Ipv4Address = x.Ipv4Address,
                                Name = x.Name,
                                LatestCommunicationTime = x.LatestTelemetry.LoggedTimeUTC,
                                PairStatus = x.PairStatus,
                                UpdatedAt = x.UpdatedAt
                            }).ToList());
                        break;
                    case DeviceTypeCategories.EnvironmentSensor:
                        var environmentSensors = await _environmentSensorRepository.GetAllEnvironmentSensorsWithTypeAndLatestTelemetryAsync(filterModel);

                        result.EnvironmentSensors = environmentSensors.GroupBy(x => x.DeviceType)
                            .ToDictionary(g => _mapper.Map<DeviceTypeDisplayModel>(g.Key!), g => g.Select(x => new EnvironmentSensorDisplayModel()
                            {
                                TemperatureCelsius = x.LatestTelemetry?.TemperatureCelsius,
                                HumidityPercent = x.LatestTelemetry?.HumidityPercent,
                                CarbonDioxidePartsPerMillion = x.LatestTelemetry?.CarbonDioxidePartsPerMillion,
                                ParticleMassPm2p5 = x.LatestTelemetry?.ParticleMassPm2p5,
                                ActiveAlerts = x.LatestTelemetry?.ActiveAlerts ?? EnvironmentAlerts.None,
                                LatestCommunicationTime = x.LatestTelemetry?.LoggedTimeUTC,
                                CreatedAt = x.CreatedAt,
                                Fingerprint = x.Fingerprint,
                                Id = x.Id,
                                Ipv4Address = x.Ipv4Address,
                                Name = x.Name,
                                PairStatus = x.PairStatus,
                                UpdatedAt = x.UpdatedAt
                            }).ToList());
                        break;
                    case DeviceTypeCategories.VentFan:
                        var ventFans = await _ventFanRepository.GetAllVentFansWithTypeAndLatestTelemetryAsync(filterModel);

                        result.VentFans = ventFans.GroupBy(x => x.DeviceType)
                            .ToDictionary(g => _mapper.Map<DeviceTypeDisplayModel>(g.Key!), g => g.Select(x => new VentFanDisplayModel()
                            {
                                FanType = x.FanType,
                                DoorState = x.LatestTelemetry?.DoorState,
                                IsDoorPositionAbnormal = x.LatestTelemetry?.IsDoorPositionAbnormal ?? false,
                                IsFanRunning = x.LatestTelemetry?.IsFanRunning,
                                IsFanJammed = x.LatestTelemetry?.IsFanJammed ?? false,
                                FanRevolutionsPerMinute = x.LatestTelemetry?.FanRevolutionsPerMinute,
                                TemperatureCelsius = x.LatestTelemetry?.TemperatureCelsius,
                                LatestCommunicationTime = x.LatestTelemetry?.LoggedTimeUTC,
                                CreatedAt = x.CreatedAt,
                                Fingerprint = x.Fingerprint,
                                Id = x.Id,
                                Ipv4Address = x.Ipv4Address,
                                Name = x.Name,
                                PairStatus = x.PairStatus,
                                UpdatedAt = x.UpdatedAt
                            }).ToList());
                        break;
                    default:
                        throw new NotImplementedException($"Device category {category} is not implemented in GetAllDevicesByTypeAsync.");
                }
            }

            return result;
        }

        public async Task<List<CameraDisplayModel>> GetAllCamerasAsync(params List<Guid> cameraIds)
        {
            var result = await _deviceRepository.GetAllDevicesAsync(cameraIds);

            return _mapper.Map<List<CameraDisplayModel>>(result);
        }

        public async Task ChangeStatusAndInvalidateCameraAsync(Guid cameraId, DevicePairStatus newStatus, string userName)
        {
            var result = await _deviceRepository.SetDeviceStatusAsync(cameraId, newStatus);

            if (!result)
            {
                throw new InvalidOperationException($"Failed to change status for camera with ID {cameraId}");
            }

            //we have to disconnect the camera in order to update the status accross services
            //and avoid the case where the camera is still considered paired in some services but not in others,
            //which can cause issues with the camera connection and pairing process
            InvalidateCamera(cameraId);

            if (newStatus == DevicePairStatus.Removed)
            {
                _alarmService.RemoveDevice(cameraId, userName);
            }
        }

        public async Task<List<NameAndIdWithStatusModel>> GetAllCameraNameAndIdAsync()
        {
            var result = await _deviceRepository.GetAllDeviceNameAndIdAsync(DeviceTypeCategories.Camera);

            return _mapper.Map<List<NameAndIdWithStatusModel>>(result);
        }

        public async Task<int> GetTotalCamerasAsync(params List<DevicePairStatus> status)
        {
            var result = await _deviceRepository.GetTotalDevicesAsync(status.ToArray());
            return result;
        }

        public async Task<string?> GetDeviceNameAsync(Guid deviceId)
        {
            return await _deviceRepository.GetDeviceNameAsync(deviceId);
        }

        public async Task<bool> DeleteDeviceAsync(Guid deviceId, string userName)
        {
            InvalidateCamera(deviceId);
            _alarmService.RemoveDevice(deviceId, userName);
            return await _deviceRepository.DeleteDeviceAsync(deviceId);
        }

        public async Task<DeviceTypeCategories> GetDeviceCategoryAsync(Guid deviceId)
        {
            return await _deviceRepository.GetDeviceCategoryAsync(deviceId)
                ?? throw new KeyNotFoundException("Device not found");
        }

        private void InvalidateCamera(Guid cameraId)
        {
            _cameraFramesManagerService.CloseProcessedFramesCameraChannel(cameraId);

            _activeCameraConnections.TryRemove(cameraId);

            _activeDeviceConnections.Disconnect(cameraId);
        }
    }
}