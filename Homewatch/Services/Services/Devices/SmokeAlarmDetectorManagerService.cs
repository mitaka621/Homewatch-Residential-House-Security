using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace Homewatch.Core.Services.Devices
{
    public class SmokeAlarmDetectorManagerService : ISmokeAlarmDetectorManagerService
    {
        private readonly TimeSpan _chirpRepeatPeriod = TimeSpan.FromDays(1);

        private readonly ISmokeAlarmTelemetryRepository _smokeAlarmDetectorRepository;
        private readonly ILogger<SmokeAlarmDetectorManagerService> _logger;
        private readonly INotificationsService _notificationService;
        private readonly ISmokeAlarmRepository _smokeAlarmRepository;
        private readonly ISmokeAlarmTestService _smokeAlarmTestService;
        private readonly IAutomationService _automationService;

        public event Action<SmokeAlarmDetectorPayloadDto>? OnNewTelemetryAdded;

        public event Action? OnEventAdded;

        public SmokeAlarmDetectorManagerService(
            ISmokeAlarmTelemetryRepository smokeAlarmDetectorRepository,
            ILogger<SmokeAlarmDetectorManagerService> logger,
            INotificationsService notificationService,
            ISmokeAlarmRepository smokeAlarmRepository,
            ISmokeAlarmTestService smokeAlarmTestService,
            IAutomationService automationService)
        {
            _smokeAlarmDetectorRepository = smokeAlarmDetectorRepository;
            _logger = logger;
            _notificationService = notificationService;
            _smokeAlarmRepository = smokeAlarmRepository;
            _smokeAlarmTestService = smokeAlarmTestService;
            _automationService = automationService;
        }

        public async Task IngestAsync(SmokeAlarmDetectorPayloadDto payload, SmokeAlarmConfigurationDto config)
        {
            var previousTelemetry = await _smokeAlarmDetectorRepository.GetLatestTelemetryForDetectorAsync(payload.DeviceId);
            var wasFireActive = previousTelemetry?.IsFire() ?? false;

            payload.IsTest = payload.Event == SmokeAlarmEvent.FireAlarm && !wasFireActive && await _smokeAlarmTestService.TryPassAsync(payload.DeviceId);

            if (!await _smokeAlarmDetectorRepository.SavePayloadAsync(payload))
            {
                _logger.LogError("Failed to save payload for device {DeviceId}: {Payload}", payload.DeviceId, payload);
                return;
            }

            var handlers = OnNewTelemetryAdded;
            if (handlers != null)
            {
                foreach (Action<SmokeAlarmDetectorPayloadDto> handler in handlers.GetInvocationList())
                {
                    var localHandler = handler;
                    _ = Task.Run(async () =>
                    {
                        try { localHandler(payload); }
                        catch (Exception ex) { _logger.LogError(ex, "Smoke alarm handler failed for device {DeviceId}", payload.DeviceId); }
                    });
                }
            }

            await AddEventsAsync(payload, previousTelemetry, config);

            if (payload.IsFire() != wasFireActive)
            {
                await _automationService.TriggerAsync(payload.DeviceId, payload.IsFire() ? AutomationEvent.FireDetected : AutomationEvent.FireCleared);
            }

            if (payload.Event == SmokeAlarmEvent.AlarmLowBatteryChirp)
            {
                _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
                {
                    Name = $"Smoke alarm low battery chirp detected - {config.DeviceName}",
                    Description = $"Change the battery of the smoke detector",
                    Icon = Icons.Material.Filled.BatterySaver,
                    IconColor = Color.Info,
                    IsUnique = true,
                    NotificationType = NotificationType.System,
                    RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
                });
            }

            var fireDetectedNotification = new CreateNotificationDto()
            {
                Name = $"FIRE DETECTED - {config.DeviceName}",
                Description = $"The smoke alarm activated",
                Icon = Icons.Material.Filled.LocalFireDepartment,
                IconColor = Color.Error,
                IsUnique = true,
                NotificationType = NotificationType.EnvironmentalAlert,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
            };

            var fireClearedNotification = new CreateNotificationDto()
            {
                Name = $"Fire alarm cleared - {config.DeviceName}",
                Description = "The smoke alarm stopped sounding",
                Icon = Icons.Material.Filled.FireExtinguisher,
                IconColor = Color.Success,
                IsUnique = true,
                NotificationType = NotificationType.EnvironmentalAlert,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
            };

            if (payload.IsFire())
            {
                await _notificationService.DismissAllNotificationsOnTopicAsync(fireClearedNotification);

                _ = _notificationService.PushNotificationToAllUsersAsync(fireDetectedNotification);
            }

            if (wasFireActive && !payload.IsFire())
            {
                await _notificationService.DismissAllNotificationsOnTopicAsync(fireDetectedNotification);

                _ = _notificationService.PushNotificationToAllUsersAsync(fireClearedNotification);
            }

            if (!payload.IsCharging)
            {
                if (payload.BatterySOCPercent > config.MinBatterySOCForAlert)
                {
                    return;
                }

                _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
                {
                    Name = $"Smoke alarm detector low battery. Charge soon - {config.DeviceName}.",
                    Description = $"The smoke alarm detector's battery state of charge is {payload.BatterySOCPercent}%. Charge it soon.",
                    Icon = Icons.Material.Filled.Battery0Bar,
                    IconColor = Color.Warning,
                    IsUnique = false,
                    NotificationType = NotificationType.System,
                    RelativeRedirectUrl = AppRoutes.DeviceConfig(config.DeviceId)
                });

                return;
            }

            if (payload.BatteryVoltage > config.MaxVoltageOverchargeWarning)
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

            if (payload.BatterySOCPercent < 100)
            {
                _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
                {
                    Name = $"Smoke alarm {config.DeviceName} is charging.",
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

        public async Task<List<SmokeAlarmOverviewDto>> GetOverviewsAsync()
        {
            return await _smokeAlarmRepository.GetSmokeAlarmOverviewsAsync();
        }

        public Task<SmokeAlarmDetectorPayloadDto?> GetLatestTelemetryAsync(Guid deviceId)
        {
            return _smokeAlarmDetectorRepository.GetLatestTelemetryForDetectorAsync(deviceId);
        }

        public Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            return _smokeAlarmDetectorRepository.GetBatteryHistoryAsync(deviceId, startUtc, endUtc);
        }

        public Task<List<SmokeAlarmEventDto>> GetEventsAsync(int skip, int count)
        {
            return _smokeAlarmDetectorRepository.GetEventsAsync(skip, count);
        }

        public Task<int> GetEventCountAsync()
        {
            return _smokeAlarmDetectorRepository.GetEventCountAsync();
        }

        private async Task AddEventsAsync(SmokeAlarmDetectorPayloadDto payload, SmokeAlarmDetectorPayloadDto? previousTelemetry, SmokeAlarmConfigurationDto config)
        {
            try
            {
                var eventTypes = await GetNewEventTypesAsync(payload, previousTelemetry, config);

                foreach (var eventType in eventTypes)
                {
                    await _smokeAlarmDetectorRepository.AddEventAsync(new SmokeAlarmEventDto
                    {
                        DeviceId = payload.DeviceId,
                        EventType = eventType,
                        LoggedTimeUTC = DateTime.UtcNow
                    });
                }

                if (eventTypes.Count > 0)
                {
                    NotifyEventAdded();
                }
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to record the smoke alarm events for device {DeviceId}", payload.DeviceId);
            }
        }

        private async Task<List<SmokeAlarmEventType>> GetNewEventTypesAsync(SmokeAlarmDetectorPayloadDto payload, SmokeAlarmDetectorPayloadDto? previousTelemetry, SmokeAlarmConfigurationDto config)
        {
            var eventTypes = new List<SmokeAlarmEventType>();

            if (payload.IsFire() && previousTelemetry?.IsFire() != true)
            {
                eventTypes.Add(SmokeAlarmEventType.FireDetected);
            }

            if (!payload.IsFire() && previousTelemetry?.IsFire() == true)
            {
                eventTypes.Add(SmokeAlarmEventType.FireCleared);
            }

            if (payload.IsAlarmBatteryLow() && await IsChirpNewAsync(payload.DeviceId))
            {
                eventTypes.Add(SmokeAlarmEventType.AlarmBatteryLow);
            }

            if (payload.IsDetectorBatteryLow(config.MinBatterySOCForAlert) && previousTelemetry?.IsDetectorBatteryLow(config.MinBatterySOCForAlert) != true)
            {
                eventTypes.Add(SmokeAlarmEventType.DetectorBatteryLow);
            }

            if (payload.IsDetectorOvercharged(config.MaxVoltageOverchargeWarning) && previousTelemetry?.IsDetectorOvercharged(config.MaxVoltageOverchargeWarning) != true)
            {
                eventTypes.Add(SmokeAlarmEventType.DetectorOvercharged);
            }

            if (payload.IsDetectorCharged() && previousTelemetry?.IsDetectorCharged() != true)
            {
                eventTypes.Add(SmokeAlarmEventType.DetectorCharged);
            }

            if (payload.IsCharging && !payload.IsDetectorCharged() && previousTelemetry?.IsCharging != true)
            {
                eventTypes.Add(SmokeAlarmEventType.DetectorCharging);
            }

            return eventTypes;
        }

        private async Task<bool> IsChirpNewAsync(Guid deviceId)
        {
            var latestChirpTime = await _smokeAlarmDetectorRepository.GetLatestEventTimeAsync(deviceId, SmokeAlarmEventType.AlarmBatteryLow);

            return latestChirpTime == null || DateTime.UtcNow - latestChirpTime > _chirpRepeatPeriod;
        }

        private void NotifyEventAdded()
        {
            foreach (var handler in OnEventAdded?.GetInvocationList().Cast<Action>() ?? [])
            {
                try
                {
                    handler();
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Smoke alarm event handler failed");
                }
            }
        }
    }
}
