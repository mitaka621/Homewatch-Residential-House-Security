using Homewatch.Contracts.Dtos.AutomationDtos;
using Homewatch.Contracts.Dtos.CameraConfigurationDtos;
using Homewatch.Contracts.Dtos.CameraDtos;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Dtos.PreprovisionAttemptDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Dtos.UserCameraLayoutDtos;
using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Dtos.VideoChunkDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Infrastructure.Data.Entities;
using Mapster;

namespace Homewatch.MapperConfiguration
{
    public class MapperRegister : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            RegisterTwoWayMap<Device, DeviceWithPreprovisionAttemptsDto>(config);

            RegisterTwoWayMap<Device, CreateDeviceDto>(config);

            RegisterTwoWayMap<CameraDisplayModel, DeviceWithPreprovisionAttemptsDto>(config);

            RegisterTwoWayMap<CameraResponseModel, CreateDeviceDto>(config);

            RegisterTwoWayMap<VideoChunk, CreateVideoChunkDto>(config);

            RegisterTwoWayMap<NameAndIdWithStatusDto, Device>(config);

            RegisterTwoWayMap<NameAndIdWithStatusDto, NameAndIdWithStatusModel>(config);

            RegisterTwoWayMap<VideoChunkShortInfoDto, VideoChunk>(config);

            RegisterTwoWayMap<DeviceType, DeviceTypeDto>(config);

            RegisterTwoWayMap<DeviceType, CreateDeviceTypeDto>(config);

            RegisterTwoWayMap<DeviceTypeDto, DeviceTypeDisplayModel>(config);

            RegisterTwoWayMap<DeviceCategorySettings, DeviceCategorySettingsDto>(config);

            RegisterTwoWayMap<DeviceCategorySettingsDto, DeviceCategorySettingsModel>(config);

            RegisterTwoWayMap<CreatePreprovisionAttemptDto, PreprovisionAttempt>(config);

            RegisterTwoWayMap<PreprovisionAttemptDto, PreprovisionAttempt>(config);

            RegisterTwoWayMap<CameraStreamingConfigurationDto, CameraConfigurationModel>(config);

            RegisterTwoWayMap<CameraConfiguration, CameraStreamingConfigurationDto>(config);

            RegisterTwoWayMap<UserCameraPositionLayout, UserCameraLayoutItemDto>(config);

            RegisterTwoWayMap<SmokeAlarmConfigurationDto, SmokeAlarmDetectorConfiguration>(config);

            RegisterTwoWayMap<SmokeAlarmDetectorPayloadDto, SmokeAlarmTelemetry>(config);

            RegisterTwoWayMap<SmokeAlarmConfigurationDto, SmokeAlarmConfigurationModel>(config);

            RegisterTwoWayMap<CameraDisplayModel, DeviceDisplayModel>(config);

            RegisterTwoWayMap<SmokeAlarmDisplayModel, DeviceDisplayModel>(config);

            RegisterTwoWayMap<DeviceDto, Device>(config);

            RegisterTwoWayMap<DeviceDto, CameraDisplayModel>(config);

            config.NewConfig<CameraDto, CameraDisplayModel>()
                .Inherits<DeviceDto, CameraDisplayModel>()
                .Map(destination => destination.SensorResolution, source => source.CameraConfiguration != null ? source.CameraConfiguration.SensorResolution : (CameraSensorResolutions?)null);

            RegisterTwoWayMap<DeviceDto, SmokeAlarmDisplayModel>(config);

            RegisterTwoWayMap<SmokeAlarmShortPayloadDto, SmokeAlarmTelemetry>(config);

            RegisterTwoWayMap<WaterLeakConfigurationDto, WaterLeakDetectorConfiguration>(config);

            RegisterTwoWayMap<WaterLeakDetectorPayloadDto, WaterLeakTelemetry>(config);

            RegisterTwoWayMap<WaterLeakConfigurationDto, WaterLeakConfigurationModel>(config);

            RegisterTwoWayMap<WaterLeakDisplayModel, DeviceDisplayModel>(config);

            RegisterTwoWayMap<DeviceDto, WaterLeakDisplayModel>(config);

            RegisterTwoWayMap<EnvironmentSensorConfigurationDto, EnvironmentSensorConfiguration>(config);

            RegisterTwoWayMap<EnvironmentSensorPayloadDto, EnvironmentTelemetry>(config);

            RegisterTwoWayMap<EnvironmentSensorConfigurationDto, EnvironmentSensorConfigurationModel>(config);

            RegisterTwoWayMap<VentFanPayloadDto, VentFanTelemetry>(config);

            RegisterTwoWayMap<DeviceStreamingHandshakeDto, DeviceStreamingHandshakeWithCameraConfigDto>(config);

            RegisterTwoWayMap<Notification, NotificationDto>(config);

            RegisterTwoWayMap<AutomationAction, AutomationActionDto>(config);
        }

        private static void RegisterTwoWayMap<TFirst, TSecond>(TypeAdapterConfig config)
        {
            config.NewConfig<TFirst, TSecond>();
            config.NewConfig<TSecond, TFirst>();
        }
    }
}
