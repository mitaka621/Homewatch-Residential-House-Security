using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Enums;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace Homewatch.Core.Services.Devices
{
    public class VentFanManagerService : IVentFanManagerService
    {
        private readonly IVentFanTelemetryRepository _ventFanTelemetryRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly INotificationsService _notificationsService;
        private readonly ILogger<VentFanManagerService> _logger;

        public event Action<VentFanPayloadDto>? OnNewTelemetryAdded;

        public VentFanManagerService(
            IVentFanTelemetryRepository ventFanTelemetryRepository,
            IDeviceRepository deviceRepository,
            INotificationsService notificationsService,
            ILogger<VentFanManagerService> logger)
        {
            _ventFanTelemetryRepository = ventFanTelemetryRepository;
            _deviceRepository = deviceRepository;
            _notificationsService = notificationsService;
            _logger = logger;
        }

        public async Task IngestAsync(VentFanPayloadDto payload)
        {
            var previousTelemetry = (await GetLatestTelemetryAsync(payload.DeviceId, 1)).FirstOrDefault();
            var wasDoorPositionAbnormal = previousTelemetry?.IsDoorPositionAbnormal ?? false;
            var wasFanJammed = previousTelemetry?.IsFanJammed ?? false;
            var wasTemperatureMissing = previousTelemetry is { TemperatureCelsius: null };
            var isTemperatureMissing = payload.TemperatureCelsius == null;

            if (!await _ventFanTelemetryRepository.SaveTelemetryAsync(payload))
            {
                _logger.LogError("Failed to save the vent fan telemetry for device {DeviceId}", payload.DeviceId);
                return;
            }

            NotifyTelemetryAdded(payload);

            if (payload.IsDoorPositionAbnormal != wasDoorPositionAbnormal)
            {
                await PushDoorPositionChangeAsync(payload);
            }

            if (payload.IsFanJammed != wasFanJammed)
            {
                await PushFanJamChangeAsync(payload);
            }

            if (isTemperatureMissing != wasTemperatureMissing)
            {
                await PushTemperatureSensorChangeAsync(payload.DeviceId, isTemperatureMissing);
            }
        }

        public async Task<List<VentFanPayloadDto>> GetLatestTelemetryAsync(Guid deviceId, int count)
        {
            return await _ventFanTelemetryRepository.GetLatestTelemetryAsync(deviceId, count);
        }

        public IAsyncEnumerable<VentFanPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            return _ventFanTelemetryRepository.GetTelemetryHistoryAsync(deviceId, startUtc, endUtc);
        }

        private void NotifyTelemetryAdded(VentFanPayloadDto payload)
        {
            foreach (var handler in OnNewTelemetryAdded?.GetInvocationList().Cast<Action<VentFanPayloadDto>>() ?? [])
            {
                try
                {
                    handler(payload);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Vent fan handler failed for device {DeviceId}", payload.DeviceId);
                }
            }
        }

        private async Task PushDoorPositionChangeAsync(VentFanPayloadDto payload)
        {
            var deviceName = await _deviceRepository.GetDeviceNameAsync(payload.DeviceId);

            var abnormalNotification = CreateNotification($"Door position abnormal - {deviceName}", "The door cannot be opened or closed. Check the door, its motors and the limit switch, then press Try again on the Fan Control page", Icons.Material.Filled.Warning, Color.Error, payload.DeviceId);

            var normalNotification = CreateNotification($"Door position is normal again - {deviceName}", "The door can be opened and closed", Icons.Material.Filled.CheckCircle, Color.Success, payload.DeviceId);

            await ReplaceNotificationAsync(payload.IsDoorPositionAbnormal, abnormalNotification, normalNotification);
        }

        private async Task PushFanJamChangeAsync(VentFanPayloadDto payload)
        {
            var deviceName = await _deviceRepository.GetDeviceNameAsync(payload.DeviceId);

            var jammedNotification = CreateNotification($"Fan jammed - {deviceName}", "The fan does not turn when it is on. Check what blocks it, its power supply and its speed wire", Icons.Material.Filled.Warning, Color.Error, payload.DeviceId);

            var solvedNotification = CreateNotification($"Fan is no longer jammed - {deviceName}", "The device does not report a jammed fan any more", Icons.Material.Filled.CheckCircle, Color.Success, payload.DeviceId);

            await ReplaceNotificationAsync(payload.IsFanJammed, jammedNotification, solvedNotification);
        }

        private async Task PushTemperatureSensorChangeAsync(Guid deviceId, bool isTemperatureMissing)
        {
            var deviceName = await _deviceRepository.GetDeviceNameAsync(deviceId);

            var failedNotification = CreateNotification($"Temperature sensor failed - {deviceName}", "The temperature sensor does not answer. Check its wiring. Without it the temperature cannot start or stop the fan", Icons.Material.Filled.Warning, Color.Error, deviceId);

            var solvedNotification = CreateNotification($"Temperature sensor works again - {deviceName}", "The device measures the temperature again", Icons.Material.Filled.CheckCircle, Color.Success, deviceId);

            await ReplaceNotificationAsync(isTemperatureMissing, failedNotification, solvedNotification);
        }

        private async Task ReplaceNotificationAsync(bool isProblemActive, CreateNotificationDto problemNotification, CreateNotificationDto solvedNotification)
        {
            await _notificationsService.DismissAllNotificationsOnTopicAsync(isProblemActive ? solvedNotification : problemNotification);

            await _notificationsService.PushNotificationToAllUsersAsync(isProblemActive ? problemNotification : solvedNotification);
        }

        private CreateNotificationDto CreateNotification(string name, string description, string icon, Color color, Guid deviceId)
        {
            return new CreateNotificationDto
            {
                Name = name,
                Description = description,
                Icon = icon,
                IconColor = color,
                IsUnique = true,
                NotificationType = NotificationType.System,
                RelativeRedirectUrl = AppRoutes.DeviceConfig(deviceId)
            };
        }
    }
}
