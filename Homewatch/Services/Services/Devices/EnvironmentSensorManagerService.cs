using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Enums;
using Microsoft.Extensions.Logging;
using MudBlazor;
using System.Collections.Concurrent;

namespace Homewatch.Core.Services.Devices
{
    public class EnvironmentSensorManagerService : IEnvironmentSensorManagerService
    {
        private readonly IEnvironmentTelemetryRepository _environmentTelemetryRepository;
        private readonly IEnvironmentAlertEvaluator _environmentAlertEvaluator;
        private readonly INotificationsService _notificationService;
        private readonly ILogger<EnvironmentSensorManagerService> _logger;

        private readonly ConcurrentDictionary<Guid, EnvironmentSensorInformationDto> _information = new();

        public event Action<EnvironmentSensorPayloadDto>? OnNewTelemetryAdded;

        public EnvironmentSensorManagerService(
            IEnvironmentTelemetryRepository environmentTelemetryRepository,
            IEnvironmentAlertEvaluator environmentAlertEvaluator,
            INotificationsService notificationService,
            ILogger<EnvironmentSensorManagerService> logger)
        {
            _environmentTelemetryRepository = environmentTelemetryRepository;
            _environmentAlertEvaluator = environmentAlertEvaluator;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task IngestAsync(EnvironmentSensorPayloadDto payload, EnvironmentSensorInformationDto information, EnvironmentSensorConfigurationDto config)
        {
            _information[payload.DeviceId] = information;

            var previousTelemetry = await _environmentTelemetryRepository.GetLatestTelemetryAsync(payload.DeviceId, _environmentAlertEvaluator.RequiredConsecutiveReadings - 1);

            var previousAlerts = previousTelemetry.FirstOrDefault()?.ActiveAlerts ?? EnvironmentAlerts.None;

            payload.ActiveAlerts = _environmentAlertEvaluator.Evaluate(payload, previousTelemetry, config);

            if (!await _environmentTelemetryRepository.SaveTelemetryAsync(payload))
            {
                _logger.LogError("Failed to save the environment telemetry for device {DeviceId}", payload.DeviceId);
                return;
            }

            NotifyTelemetryAdded(payload);

            foreach (var alert in Enum.GetValues<EnvironmentAlerts>().Where(x => x != EnvironmentAlerts.None))
            {
                var isActive = payload.ActiveAlerts.HasFlag(alert);

                if (isActive == previousAlerts.HasFlag(alert))
                {
                    continue;
                }

                await PushAlertChangeAsync(alert, isActive, config);
            }
        }

        public async Task<EnvironmentSensorPayloadDto?> GetLatestTelemetryAsync(Guid deviceId)
        {
            return (await _environmentTelemetryRepository.GetLatestTelemetryAsync(deviceId, 1)).FirstOrDefault();
        }

        public IAsyncEnumerable<EnvironmentSensorPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            return _environmentTelemetryRepository.GetTelemetryHistoryAsync(deviceId, startUtc, endUtc);
        }

        public EnvironmentSensorInformationDto? GetInformation(Guid deviceId)
        {
            return _information.GetValueOrDefault(deviceId);
        }

        private void NotifyTelemetryAdded(EnvironmentSensorPayloadDto payload)
        {
            foreach (var handler in OnNewTelemetryAdded?.GetInvocationList().Cast<Action<EnvironmentSensorPayloadDto>>() ?? [])
            {
                try
                {
                    handler(payload);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Environment sensor handler failed for device {DeviceId}", payload.DeviceId);
                }
            }
        }

        private async Task PushAlertChangeAsync(EnvironmentAlerts alert, bool isActive, EnvironmentSensorConfigurationDto config)
        {
            var (title, clearedTitle, advice, icon, color) = DescribeAlert(alert);

            var alertNotification = CreateNotification($"{title} - {config.DeviceName}", advice, icon, color, config.DeviceId);

            var clearedNotification = CreateNotification($"{clearedTitle} - {config.DeviceName}", "The readings are back within your limits", Icons.Material.Filled.CheckCircle, Color.Success, config.DeviceId);

            await _notificationService.DismissAllNotificationsOnTopicAsync(isActive ? clearedNotification : alertNotification);

            if (!_environmentAlertEvaluator.IsAlertEnabled(alert, config))
            {
                return;
            }

            await _notificationService.PushNotificationToAllUsersAsync(isActive ? alertNotification : clearedNotification);
        }

        private CreateNotificationDto CreateNotification(string name, string description, string icon, Color color, Guid deviceId)
        {
            return new CreateNotificationDto()
            {
                Name = name,
                Description = description,
                Icon = icon,
                IconColor = color,
                IsUnique = true,
                NotificationType = NotificationType.EnvironmentalAlert,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(deviceId)
            };
        }

        //the advice must not contain the measured value, because the text identifies the notification when it has to be dismissed later
        private (string Title, string ClearedTitle, string Advice, string Icon, Color Color) DescribeAlert(EnvironmentAlerts alert)
        {
            return alert switch
            {
                EnvironmentAlerts.TemperatureLow => ("Temperature too low", "Temperature is normal again", "Turn on the heating or close open windows", Icons.Material.Filled.AcUnit, Color.Info),
                EnvironmentAlerts.TemperatureHigh => ("Temperature too high", "Temperature is normal again", "Cool the room and drink enough water", Icons.Material.Filled.Thermostat, Color.Warning),
                EnvironmentAlerts.HumidityLow => ("Air too dry", "Humidity is normal again", "Use a humidifier or lower the heating", Icons.Material.Filled.WaterDrop, Color.Warning),
                EnvironmentAlerts.HumidityHigh => ("Air too humid", "Humidity is normal again", "Ventilate or use a dehumidifier to prevent mould", Icons.Material.Filled.WaterDrop, Color.Warning),
                EnvironmentAlerts.CarbonDioxideHigh => ("Carbon dioxide too high", "Carbon dioxide is normal again", "Open a window to bring in fresh air", Icons.Material.Filled.Co2, Color.Error),
                EnvironmentAlerts.ParticleMassPm2p5High => ("Fine particles (PM2.5) too high", "Fine particles (PM2.5) are normal again", "Look for smoke or cooking fumes, then ventilate or run an air purifier", Icons.Material.Filled.Grain, Color.Error),
                EnvironmentAlerts.ParticleMassPm10High => ("Coarse particles (PM10) too high", "Coarse particles (PM10) are normal again", "Look for a source of dust, then ventilate or run an air purifier", Icons.Material.Filled.Grain, Color.Error),
                EnvironmentAlerts.VolatileOrganicCompoundsHigh => ("Volatile organic compounds too high", "Volatile organic compounds are normal again", "Ventilate and remove sources such as paint, cleaning products or solvents", Icons.Material.Filled.Science, Color.Warning),
                EnvironmentAlerts.NitrogenOxidesHigh => ("Nitrogen oxides too high", "Nitrogen oxides are normal again", "Check gas stoves and other flames, then ventilate", Icons.Material.Filled.GasMeter, Color.Error),
                _ => throw new ArgumentOutOfRangeException(nameof(alert), alert, null)
            };
        }
    }
}
