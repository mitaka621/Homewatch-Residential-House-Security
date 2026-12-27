using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace Homewatch.Core.BackgroundServices
{
    public class DeviceResponseWatchdogService : BackgroundService
    {
        private static readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

        private readonly IDeviceCategorySettingsService _deviceCategorySettingsService;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IEnumerable<IDeviceTelemetryRepository> _telemetryRepositories;
        private readonly IAlarmService _alarmService;
        private readonly INotificationsService _notificationsService;
        private readonly ILogger<DeviceResponseWatchdogService> _logger;

        public DeviceResponseWatchdogService(
            IDeviceCategorySettingsService deviceCategorySettingsService,
            IDeviceRepository deviceRepository,
            IEnumerable<IDeviceTelemetryRepository> telemetryRepositories,
            IAlarmService alarmService,
            INotificationsService notificationsService,
            ILogger<DeviceResponseWatchdogService> logger)
        {
            _deviceCategorySettingsService = deviceCategorySettingsService;
            _deviceRepository = deviceRepository;
            _telemetryRepositories = telemetryRepositories;
            _alarmService = alarmService;
            _notificationsService = notificationsService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(_checkInterval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await CheckDevicesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "The device response watchdog check failed");
                }
            }
        }

        private async Task CheckDevicesAsync()
        {
            var allSettings = await _deviceCategorySettingsService.GetAllAsync();

            foreach (var telemetryRepository in _telemetryRepositories)
            {
                var settings = allSettings.First(x => x.DeviceCategory == telemetryRepository.DeviceCategory);
                var period = settings.ExpectedCommunicationPeriod.ToTimeSpan();

                if (period == null)
                {
                    continue;
                }

                var latestTelemetryTimes = await telemetryRepository.GetLatestTelemetryTimesAsync();

                foreach (var device in await _deviceRepository.GetPairedDeviceResponseStatesAsync(settings.DeviceCategory))
                {
                    var latestTelemetryTime = latestTelemetryTimes.GetValueOrDefault(device.Id);
                    var silentSince = latestTelemetryTime > device.LastChangedAt ? latestTelemetryTime : device.LastChangedAt;

                    if (DateTime.UtcNow - silentSince <= period)
                    {
                        continue;
                    }

                    await ReportSilentDeviceAsync(device, settings, silentSince);
                }
            }
        }

        private async Task ReportSilentDeviceAsync(DeviceResponseStateDto device, DeviceCategorySettingsModel settings, DateTime silentSince)
        {
            _logger.LogWarning("{DeviceCategory} {DeviceId} has sent nothing since {SilentSince}", settings.DeviceCategory, device.Id, silentSince);

            var periodName = MiscUtilities.GetDisplayNameAttributeValue(settings.ExpectedCommunicationPeriod).ToLowerInvariant();
            var description = $"The device response watchdog has received nothing from this device since {silentSince.ToLocalTime():dd.MM.yyyy HH:mm:ss}. The expected communication period is set to {periodName} and can be changed on the Device Types page in the settings.";

            if (settings.MissedCommunicationAction == MissedCommunicationAction.TriggerAlarm
                && _alarmService.Trigger(device.Id, AlarmTriggerSource.ResponseWatchdog, description))
            {
                return;
            }

            await _notificationsService.PushNotificationToAllUsersAsync(new CreateNotificationDto
            {
                Name = $"Device not responding - {device.Name}",
                Description = description,
                Icon = Icons.Material.Filled.SensorsOff,
                IconColor = Color.Warning,
                IsUnique = true,
                NotificationType = NotificationType.System,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(device.Id)
            });
        }
    }
}
