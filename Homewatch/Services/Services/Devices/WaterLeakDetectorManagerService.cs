using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Contracts.Enums;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace Homewatch.Core.Services.Devices
{
    public class WaterLeakDetectorManagerService : IWaterLeakDetectorManagerService
    {
        private readonly IWaterLeakTelemetryRepository _waterLeakTelemetryRepository;
        private readonly ILogger<WaterLeakDetectorManagerService> _logger;
        private readonly INotificationsService _notificationService;

        public event Action<WaterLeakDetectorPayloadDto>? OnNewTelemetryAdded;

        public WaterLeakDetectorManagerService(
            IWaterLeakTelemetryRepository waterLeakTelemetryRepository,
            ILogger<WaterLeakDetectorManagerService> logger,
            INotificationsService notificationService)
        {
            _waterLeakTelemetryRepository = waterLeakTelemetryRepository;
            _logger = logger;
            _notificationService = notificationService;
        }

        public async Task IngestAsync(WaterLeakDetectorPayloadDto payload, WaterLeakConfigurationDto config)
        {
            var previousTelemetry = await _waterLeakTelemetryRepository.GetLatestTelemetryForDetectorAsync(payload.DeviceId);

            if (!await _waterLeakTelemetryRepository.SavePayloadAsync(payload))
            {
                _logger.LogError("Failed to save payload for device {DeviceId}: {Payload}", payload.DeviceId, payload);
                return;
            }

            var handlers = OnNewTelemetryAdded;
            if (handlers != null)
            {
                foreach (Action<WaterLeakDetectorPayloadDto> handler in handlers.GetInvocationList())
                {
                    var localHandler = handler;
                    _ = Task.Run(async () =>
                    {
                        try { localHandler(payload); }
                        catch (Exception ex) { _logger.LogError(ex, "Water leak handler failed for device {DeviceId}", payload.DeviceId); }
                    });
                }
            }

            var waterLeakNotification = new CreateNotificationDto()
            {
                Name = $"WATER LEAK DETECTED - {config.DeviceName}",
                Description = "Water was detected on the sensing rope",
                Icon = Icons.Material.Filled.WaterDrop,
                IconColor = Color.Error,
                IsUnique = true,
                NotificationType = NotificationType.EnvironmentalAlert,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
            };

            var waterLeakCleared = new CreateNotificationDto()
            {
                Name = $"Water leak cleared - {config.DeviceName}",
                Description = "The sensing rope has stayed dry for several checks in a row",
                Icon = Icons.Material.Filled.FormatColorReset,
                IconColor = Color.Success,
                IsUnique = true,
                NotificationType = NotificationType.EnvironmentalAlert,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
            };

            if (payload.IsLeakActive)
            {
                await _notificationService.DismissAllNotificationsOnTopicAsync(waterLeakCleared);

                _ = _notificationService.PushNotificationToAllUsersAsync(waterLeakNotification);
            }

            if (previousTelemetry?.IsLeakActive == true && !payload.IsLeakActive)
            {
                await _notificationService.DismissAllNotificationsOnTopicAsync(waterLeakNotification);

                _ = _notificationService.PushNotificationToAllUsersAsync(waterLeakCleared);
            }

            if (!payload.IsCharging)
            {
                if (payload.BatteryStateOfChargePercent > config.MinimumBatteryStateOfChargeForAlert)
                {
                    return;
                }

                _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
                {
                    Name = $"Low battery - {config.DeviceName}",
                    Description = $"The water leak detector's battery state of charge is {payload.BatteryStateOfChargePercent}%. Charge it soon.",
                    Icon = Icons.Material.Filled.Battery0Bar,
                    IconColor = Color.Warning,
                    IsUnique = false,
                    NotificationType = NotificationType.System,
                    RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
                });

                return;
            }

            if (payload.BatteryVoltage > config.MaximumVoltageOverchargeWarning)
            {
                _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
                {
                    Name = $"Overcharge warning for {config.DeviceName}",
                    Description = $"IMMEDIATELY disconnect the device from the charger. Risk of fire and explosion. Battery cell voltage {payload.BatteryVoltage}V",
                    Icon = Icons.Material.Filled.BatteryAlert,
                    IconColor = Color.Error,
                    NotificationType = NotificationType.System,
                    RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId),
                    IsUnique = true,
                });

                return;
            }

            if (payload.BatteryStateOfChargePercent < 100)
            {
                _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
                {
                    Name = $"Water leak detector {config.DeviceName} is charging.",
                    Description = "Battery level and device status will be synced with the server every 30 min.",
                    Icon = Icons.Material.Filled.BatteryChargingFull,
                    IconColor = Color.Info,
                    IsUnique = true,
                    NotificationType = NotificationType.System,
                    RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
                });

                return;
            }

            _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
            {
                Name = $"Battery Charged - {config.DeviceName}",
                Description = "Battery level state of charge is 100%",
                Icon = Icons.Material.Filled.Battery6Bar,
                IconColor = Color.Success,
                IsUnique = true,
                NotificationType = NotificationType.System,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
            });
        }

        public Task<WaterLeakDetectorPayloadDto?> GetLatestTelemetryAsync(Guid deviceId)
        {
            return _waterLeakTelemetryRepository.GetLatestTelemetryForDetectorAsync(deviceId);
        }

        public Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            return _waterLeakTelemetryRepository.GetBatteryHistoryAsync(deviceId, startUtc, endUtc);
        }
    }
}
