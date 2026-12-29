using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Enums;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace Homewatch.Core.Services.Security
{
    public class AlarmService : IAlarmService
    {
        private readonly ILogger<AlarmService> _logger;
        private readonly IDeviceCommandDispatcher _deviceCommandDispatcher;
        private readonly INotificationsService _notificationService;
        private readonly IDeviceRepository _deviceRepository;

        private HashSet<Guid> _devicesRaisedTheAlarm = new();
        //held while the commands are queued, so every device receives them in the order in which the alarm changed
        private readonly object _alarmLock = new();

        public event Action? AlarmStopped;

        public event Action<Guid>? NewDeviceRaisedTheAlarm;

        public bool IsAlarmActive
        {
            get
            {
                lock (_alarmLock)
                {
                    return _devicesRaisedTheAlarm.Count > 0;
                }
            }
        }

        public AlarmService(ILogger<AlarmService> logger, IDeviceCommandDispatcher deviceCommandDispatcher, INotificationsService notificationService, IDeviceRepository deviceRepository)
        {
            _logger = logger;
            _deviceCommandDispatcher = deviceCommandDispatcher;
            _notificationService = notificationService;
            _deviceRepository = deviceRepository;
        }

        public bool DidDeviceRaiseTheAlarm(Guid deviceId)
        {
            lock (_alarmLock)
            {
                return _devicesRaisedTheAlarm.Contains(deviceId);
            }
        }

        public bool Trigger(Guid deviceId, AlarmTriggerSource source = AlarmTriggerSource.Device, string description = "")
        {
            lock (_alarmLock)
            {
                if (!_devicesRaisedTheAlarm.Add(deviceId))
                {
                    return false;
                }

                if (_devicesRaisedTheAlarm.Count == 1)
                {
                    _deviceCommandDispatcher.EnqueueAlarmCommandForAllDevices(AlarmCommand.TriggerSecurityAlarm);
                }
            }

            NotifyHandlers(NewDeviceRaisedTheAlarm, deviceId);

            _ = PushNotificationForNewAlarmTriggerAsync(deviceId, source, description);

            return true;
        }

        public void ResetAll(string userName)
        {
            lock (_alarmLock)
            {
                _devicesRaisedTheAlarm = new HashSet<Guid>();

                ResetDevices(userName);
            }
        }

        public void RemoveDevice(Guid deviceId, string userName)
        {
            lock (_alarmLock)
            {
                if (_devicesRaisedTheAlarm.Remove(deviceId) && _devicesRaisedTheAlarm.Count == 0)
                {
                    ResetDevices(userName);
                }
            }
        }

        public void SendCurrentState(Guid deviceId)
        {
            lock (_alarmLock)
            {
                var command = _devicesRaisedTheAlarm.Count > 0 ? AlarmCommand.TriggerSecurityAlarm : AlarmCommand.ResetSecurityAlarm;

                _deviceCommandDispatcher.TryEnqueueCommand(deviceId, (byte)command);
            }
        }

        private void ResetDevices(string userName)
        {
            _deviceCommandDispatcher.EnqueueAlarmCommandForAllDevices(AlarmCommand.ResetSecurityAlarm);

            NotifyHandlers(AlarmStopped);

            PushNotificationForAlarmReset(userName);
        }

        private void NotifyHandlers(Action<Guid>? handlers, Guid deviceId)
        {
            foreach (var handler in handlers?.GetInvocationList().Cast<Action<Guid>>() ?? [])
            {
                try
                {
                    handler(deviceId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Alarm handler threw for device {DeviceId}", deviceId);
                }
            }
        }

        private void NotifyHandlers(Action? handlers)
        {
            foreach (var handler in handlers?.GetInvocationList().Cast<Action>() ?? [])
            {
                try
                {
                    handler();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Alarm handler threw when the alarm was reset");
                }
            }
        }

        private async Task PushNotificationForNewAlarmTriggerAsync(Guid deviceId, AlarmTriggerSource source, string description)
        {
            var deviceName = await _deviceRepository.GetDeviceNameAsync(deviceId);

            await _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
            {
                Name = source == AlarmTriggerSource.ResponseWatchdog
                    ? $"Alarm triggered by the device response watchdog - {deviceName}"
                    : $"Alarm triggered by - {deviceName}",
                Description = description,
                Icon = @Icons.Material.Filled.NotificationsActive,
                IconColor = Color.Error,
                IsUnique = false,
                NotificationType = NotificationType.Security,
                //todo - to redirect to the replay page with the time set (and camera if the alerting device is a camera)
                RelativeRedirectUrl = "/"
            });
        }

        private void PushNotificationForAlarmReset(string userName)
        {
            _ = _notificationService.PushNotificationToAllUsersAsync(new CreateNotificationDto()
            {
                Name = $"Alarm reset by - {userName}",
                Description = "The alarm was stopped for all devices.",
                Icon = @Icons.Material.Filled.NotificationsOff,
                IconColor = Color.Warning,
                IsUnique = false,
                NotificationType = NotificationType.Security,
            });
        }
    }
}
