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
        private const int _recentReportCount = 60;
        private const int _olderReportCount = 1000;

        private readonly TimeSpan _confirmationDuration = TimeSpan.FromSeconds(40);
        private readonly TimeSpan _maximumReportGap = TimeSpan.FromSeconds(20);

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
            var previousReports = await GetLatestTelemetryAsync(payload.DeviceId, _recentReportCount);
            var previousTelemetry = previousReports.FirstOrDefault();
            var wasDoorPositionAbnormal = previousTelemetry?.IsDoorPositionAbnormal ?? false;
            var wasFanJammed = previousTelemetry?.IsFanJammed ?? false;
            var wasTemperatureMissing = previousTelemetry != null && previousTelemetry.TemperatureCelsius == null;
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

            await CheckLimitSwitchOfClosedDoorAsync(payload, previousReports);
            await CheckLimitSwitchOfOpenDoorAsync(payload, previousReports);
            await CheckSwitchedOffFanAsync(payload, previousReports);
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

        private async Task CheckLimitSwitchOfClosedDoorAsync(VentFanPayloadDto payload, List<VentFanPayloadDto> previousReports)
        {
            var isNotPressed = await GetConfirmedChangeAsync(payload, previousReports, VentDoorState.Closed, x => GetLimitSwitchProblem(x, VentDoorState.Closed));

            if (isNotPressed == null)
            {
                return;
            }

            var deviceName = await _deviceRepository.GetDeviceNameAsync(payload.DeviceId);

            var notPressedNotification = CreateNotification($"Limit switch not pressed - {deviceName}",
                "The door is reported as closed, but it does not press the limit switch. Check whether the door is fully closed, the limit switch and its wiring",
                Icons.Material.Filled.Warning,
                Color.Error,
                payload.DeviceId);

            var solvedNotification = CreateNotification($"Limit switch is pressed again - {deviceName}",
                "The closed door presses the limit switch",
                Icons.Material.Filled.CheckCircle,
                Color.Success, payload.DeviceId);

            await PushLimitSwitchChangeAsync(payload, isNotPressed.Value, notPressedNotification, solvedNotification);
        }

        private async Task CheckLimitSwitchOfOpenDoorAsync(VentFanPayloadDto payload, List<VentFanPayloadDto> previousReports)
        {
            var isPressed = await GetConfirmedChangeAsync(payload, previousReports, VentDoorState.Open, x => GetLimitSwitchProblem(x, VentDoorState.Open));

            if (isPressed == null)
            {
                return;
            }

            var deviceName = await _deviceRepository.GetDeviceNameAsync(payload.DeviceId);

            var pressedNotification = CreateNotification($"Limit switch pressed while the door is open - {deviceName}", "The door is reported as open, but the limit switch is pressed. Check whether the door fell shut, the limit switch and its wiring", Icons.Material.Filled.Warning, Color.Error, payload.DeviceId);

            var solvedNotification = CreateNotification($"Limit switch is released again - {deviceName}", "The open door does not press the limit switch", Icons.Material.Filled.CheckCircle, Color.Success, payload.DeviceId);

            await PushLimitSwitchChangeAsync(payload, isPressed.Value, pressedNotification, solvedNotification);
        }

        private async Task CheckSwitchedOffFanAsync(VentFanPayloadDto payload, List<VentFanPayloadDto> previousReports)
        {
            var isTurning = await GetConfirmedChangeAsync(payload, previousReports, VentDoorState.Closed, GetSwitchedOffFanProblem);

            if (isTurning == null)
            {
                return;
            }

            var deviceName = await _deviceRepository.GetDeviceNameAsync(payload.DeviceId);

            var turningNotification = CreateNotification($"Fan turns while it is switched off - {deviceName}", "The fan is switched off, but its speed is not 0. Check the fan relay and the speed wire", Icons.Material.Filled.Warning, Color.Error, payload.DeviceId);

            var solvedNotification = CreateNotification($"Fan no longer turns while it is switched off - {deviceName}", "The fan is switched off and its speed is 0", Icons.Material.Filled.CheckCircle, Color.Success, payload.DeviceId);

            await ReplaceNotificationAsync(isTurning.Value, turningNotification, solvedNotification);
        }

        private bool? GetLimitSwitchProblem(VentFanPayloadDto report, VentDoorState doorState)
        {
            if (report.IsDoorPositionAbnormal)
            {
                return false;
            }

            return report.DoorState == doorState ? report.IsLimitSwitchEngaged != (doorState == VentDoorState.Closed) : null;
        }

        private bool? GetSwitchedOffFanProblem(VentFanPayloadDto report)
        {
            var isDoorSurelyClosed = report.DoorState == VentDoorState.Closed && report.IsLimitSwitchEngaged;

            return isDoorSurelyClosed && !report.IsFanRunning ? report.FanRevolutionsPerMinute > 0 : null;
        }

        private async Task<bool?> GetConfirmedChangeAsync(VentFanPayloadDto payload, List<VentFanPayloadDto> previousReports, VentDoorState doorState, Func<VentFanPayloadDto, bool?> getProblem)
        {
            var isActive = GetConfirmedProblem(previousReports.Prepend(payload), getProblem);

            if (isActive == null)
            {
                return null;
            }

            var wasActive = GetConfirmedProblem(previousReports, getProblem)
                ?? GetConfirmedProblem(await _ventFanTelemetryRepository.GetLatestTelemetryForDoorStateAsync(payload.DeviceId, doorState, payload.LoggedTimeUTC, _olderReportCount), getProblem)
                ?? false;

            return isActive == wasActive ? null : isActive;
        }

        private bool? GetConfirmedProblem(IEnumerable<VentFanPayloadDto> reportsFromNewest, Func<VentFanPayloadDto, bool?> getProblem)
        {
            VentFanPayloadDto? newerReport = null;
            var periodEnd = DateTime.MinValue;

            foreach (var report in reportsFromNewest)
            {
                var isProblem = getProblem(report);

                if (newerReport == null || isProblem != getProblem(newerReport) || newerReport.LoggedTimeUTC - report.LoggedTimeUTC > _maximumReportGap)
                {
                    periodEnd = report.LoggedTimeUTC;
                }

                if (isProblem != null && (report.IsDoorPositionAbnormal || periodEnd - report.LoggedTimeUTC >= _confirmationDuration))
                {
                    return isProblem;
                }

                newerReport = report;
            }

            return null;
        }

        private async Task PushLimitSwitchChangeAsync(VentFanPayloadDto payload, bool isProblemActive, CreateNotificationDto problemNotification, CreateNotificationDto solvedNotification)
        {
            if (payload.IsDoorPositionAbnormal)
            {
                await _notificationsService.DismissAllNotificationsOnTopicAsync(problemNotification);
                return;
            }

            await ReplaceNotificationAsync(isProblemActive, problemNotification, solvedNotification);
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
