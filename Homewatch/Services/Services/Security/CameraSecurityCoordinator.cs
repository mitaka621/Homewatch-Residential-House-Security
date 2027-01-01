using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.CameraConfigurationDtos;
using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Dtos.TelemetryDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Homewatch.Core.Services.Security
{
    public class CameraSecurityCoordinator :
        ICameraSecurityCoordinator,
        ICameraSecurityService,
        ICameraLiveTelemetry,
        ICameraStatusNotifier
    {
        private static readonly TimeSpan _notifyThrottle = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan _resetGrace = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan _awaitClearTimeout = TimeSpan.FromSeconds(10);

        private readonly ILogger<CameraSecurityCoordinator> _logger;
        private readonly ICameraConfigurationRepository _deviceRepository;
        private readonly ISystemSettingsService _systemSettingsService;
        private readonly IAlarmService _alarmService;
        private readonly IDeviceCommandDispatcher _deviceCommandDispatcher;

        private readonly ConcurrentDictionary<Guid, CameraState> _states = new();

        private readonly SemaphoreSlim _thresholdsLock = new(1, 1);
        private volatile bool _thresholdsLoaded;
        private volatile SecurityThresholds _thresholds = new(4, 60, 80);

        public event Action<Guid>? StatusChanged;

        public event Action<SensorResolutionRejectedDto>? SensorResolutionRejected;

        public CameraSecurityCoordinator(
            ILogger<CameraSecurityCoordinator> logger,
            ICameraConfigurationRepository deviceRepository,
            ISystemSettingsService systemSettingsService,
            IAlarmService alarmService,
            IDeviceCommandDispatcher deviceCommandDispatcher)
        {
            _logger = logger;
            _deviceRepository = deviceRepository;
            _systemSettingsService = systemSettingsService;
            _alarmService = alarmService;
            _deviceCommandDispatcher = deviceCommandDispatcher;

            _alarmService.AlarmStopped += OnAlarmStopped;
            _alarmService.NewDeviceRaisedTheAlarm += NotifyStatusChanged;
        }

        public async Task OnCameraConnectedAsync(Guid cameraId)
        {
            await EnsureThresholdsLoadedAsync();

            var config = await _deviceRepository.GetDeviceSecurityConfigAsync(cameraId);

            var state = _states.GetOrAdd(cameraId, _ => new CameraState());

            bool isResetUnconfirmed;
            lock (state.Sync)
            {
                //the camera went offline before the reset reached it, so it still reports the movement from before the reset
                isResetUnconfirmed = state.AwaitingClear;

                if (isResetUnconfirmed)
                {
                    SuppressTamper(state);
                }

                state.Armed = config?.SecurityArmed ?? false;
                state.CaseSensorInstalled = config?.CaseSensorInstalled ?? true;
                state.MovementThresholdOffset = config?.MovementThresholdOffset ?? 0;
                state.RotationThresholdOffset = config?.RotationThresholdOffset ?? 0;
                state.SensorResolution = config?.SensorResolution ?? CameraSensorResolutions.Resolution2048x1536;
                state.Connected = true;
            }

            PushConfigToDevice(cameraId, state);

            if (isResetUnconfirmed)
            {
                ClearMotionEvents(cameraId, state);
            }

            NotifyStatusChanged(cameraId);
        }

        public async Task<CameraSensorResolutions> SyncCameraResolutionAsync(Guid cameraId, CameraSensorResolutions reportedResolution)
        {
            var state = _states.GetOrAdd(cameraId, _ => new CameraState());

            CameraSensorResolutions requestedResolution;
            bool isChangePending;

            lock (state.Sync)
            {
                requestedResolution = state.SensorResolution;
                isChangePending = state.IsSensorResolutionChangePending;
                state.IsSensorResolutionChangePending = false;
            }

            if (isChangePending)
            {
                PushSensorResolutionToDevice(cameraId, requestedResolution);
                return requestedResolution;
            }

            await _deviceRepository.SetSensorResolutionAsync(cameraId, reportedResolution);

            _logger.LogWarning(
                "Camera {CameraId} does not support {RequestedResolution} and kept {ReportedResolution}",
                cameraId,
                requestedResolution,
                reportedResolution);

            lock (state.Sync)
            {
                state.SensorResolution = reportedResolution;
            }

            NotifySensorResolutionRejected(new SensorResolutionRejectedDto
            {
                CameraId = cameraId,
                RequestedResolution = requestedResolution,
                AppliedResolution = reportedResolution
            });

            return reportedResolution;
        }

        public void OnCameraDisconnected(Guid cameraId)
        {
            if (!_states.TryGetValue(cameraId, out var state))
            {
                return;
            }

            lock (state.Sync)
            {
                state.Connected = false;
                state.Warning = false;
            }

            NotifyStatusChanged(cameraId);
        }

        public void Ingest(CameraTelemetrySampleDto sample)
        {
            var state = _states.GetOrAdd(sample.CameraId, _ => new CameraState());

            bool isTampered;
            bool notify;

            lock (state.Sync)
            {
                state.Latest = sample;
                state.Connected = true;

                var thresholds = _thresholds;
                bool warning = false;

                List<string> cameraSecurityProblems = new();

                if (sample.Fps < thresholds.MinFps)
                {
                    warning = true;
                    cameraSecurityProblems.Add($"Low FPS ({sample.Fps:0.0})");
                }

                if (sample.TempHumiditySensorPresent && sample.TemperatureC > thresholds.MaxTemperatureC)
                {
                    warning = true;
                    cameraSecurityProblems.Add($"High temperature ({sample.TemperatureC:0.0} C)");
                }

                if (sample.TempHumiditySensorPresent && sample.HumidityPercent > thresholds.MaxHumidityPercent)
                {
                    warning = true;
                    cameraSecurityProblems.Add($"High humidity ({sample.HumidityPercent:0} %)");
                }

                var previousWarning = state.Warning;
                state.Warning = warning;
                state.WarningReason = string.Join(". ", cameraSecurityProblems);

                var caseTamper = state.CaseSensorInstalled && sample.CaseOpen;
                var motionTamper = sample.MotionEvents != CameraMotionEvents.None || sample.MotionActive;
                var anyTamper = caseTamper || motionTamper;

                var now = DateTime.UtcNow;

                if (state.AwaitingClear && (!anyTamper || now >= state.AwaitingClearUntil))
                {
                    state.AwaitingClear = false;
                }

                var suppressed = state.AwaitingClear || now < state.SuppressTamperUntil;

                isTampered = state.Armed && !suppressed && anyTamper;
                state.HasReportedTamper |= isTampered;

                if (previousWarning != warning || now - state.LastNotifyUtc >= _notifyThrottle)
                {
                    state.LastNotifyUtc = now;
                    notify = true;
                }
                else
                {
                    notify = false;
                }
            }

            if (isTampered)
            {
                _alarmService.Trigger(sample.CameraId);
            }

            if (notify)
            {
                NotifyStatusChanged(sample.CameraId);
            }
        }

        public async Task ArmAsync(Guid cameraId, bool armed, string userName)
        {
            await _deviceRepository.SetSecurityArmedAsync(cameraId, armed);

            var state = _states.GetOrAdd(cameraId, _ => new CameraState());
            lock (state.Sync)
            {
                state.Armed = armed;
                SuppressTamper(state);
            }

            _alarmService.RemoveDevice(cameraId, userName);
            ClearMotionEvents(cameraId, state);

            NotifyStatusChanged(cameraId);
        }

        public async Task SetCaseSensorInstalledAsync(Guid cameraId, bool installed)
        {
            await _deviceRepository.SetCaseSensorInstalledAsync(cameraId, installed);

            var state = _states.GetOrAdd(cameraId, _ => new CameraState());
            lock (state.Sync)
            {
                state.CaseSensorInstalled = installed;
            }

            PushConfigToDevice(cameraId, state);

            NotifyStatusChanged(cameraId);
        }

        public async Task SetMovementThresholdsAsync(Guid cameraId, double movementThresholdOffset, double rotationThresholdOffset)
        {
            if (movementThresholdOffset < 0)
            {
                movementThresholdOffset = 0;
            }

            if (rotationThresholdOffset < 0)
            {
                rotationThresholdOffset = 0;
            }

            await _deviceRepository.SetMovementThresholdsAsync(cameraId, movementThresholdOffset, rotationThresholdOffset);

            var state = _states.GetOrAdd(cameraId, _ => new CameraState());
            lock (state.Sync)
            {
                state.MovementThresholdOffset = movementThresholdOffset;
                state.RotationThresholdOffset = rotationThresholdOffset;
            }

            PushConfigToDevice(cameraId, state);

            NotifyStatusChanged(cameraId);
        }

        public bool RequestSensorResolutionChange(Guid cameraId, CameraSensorResolutions sensorResolution)
        {
            var state = _states.GetOrAdd(cameraId, _ => new CameraState());

            lock (state.Sync)
            {
                state.SensorResolution = sensorResolution;
                state.IsSensorResolutionChangePending = !state.Connected;

                if (state.IsSensorResolutionChangePending)
                {
                    return false;
                }
            }

            if (PushSensorResolutionToDevice(cameraId, sensorResolution))
            {
                return true;
            }

            lock (state.Sync)
            {
                state.IsSensorResolutionChangePending = true;
            }

            return false;
        }

        public async Task RefreshThresholdsAsync()
        {
            await LoadThresholdsAsync();
            _thresholdsLoaded = true;
        }

        public CameraTelemetrySampleDto? GetLatest(Guid cameraId)
        {
            return _states.TryGetValue(cameraId, out var state) ? state.Latest : null;
        }

        public CameraLiveStatusDto GetLiveStatus(Guid cameraId)
        {
            var status = new CameraLiveStatusDto { CameraId = cameraId, AlarmActive = _alarmService.DidDeviceRaiseTheAlarm(cameraId) };

            if (_states.TryGetValue(cameraId, out var state))
            {
                lock (state.Sync)
                {
                    status.Online = state.Connected;
                    status.SecurityArmed = state.Armed;
                    status.Warning = state.Warning;
                    status.WarningReason = state.WarningReason;
                }
            }

            return status;
        }

        public CameraSecurityStatusDto GetStatus(Guid cameraId)
        {
            var status = new CameraSecurityStatusDto
            {
                CameraId = cameraId,
                CaseSensorInstalled = true,
                AlarmActive = _alarmService.DidDeviceRaiseTheAlarm(cameraId)
            };

            if (_states.TryGetValue(cameraId, out var state))
            {
                lock (state.Sync)
                {
                    status.Online = state.Connected;
                    status.SecurityArmed = state.Armed;
                    status.CaseSensorInstalled = state.CaseSensorInstalled;
                    status.MovementThresholdOffset = state.MovementThresholdOffset;
                    status.RotationThresholdOffset = state.RotationThresholdOffset;

                    var latest = state.Latest;
                    if (latest != null)
                    {
                        status.HasTelemetry = true;
                        status.CaseOpen = latest.CaseOpen;
                        status.MotionActive = latest.MotionActive;
                        status.MotionEvents = latest.MotionEvents;
                        status.TempHumiditySensorPresent = latest.TempHumiditySensorPresent;
                        status.MotionSensorPresent = latest.MotionSensorPresent;
                        status.TemperatureC = latest.TemperatureC;
                        status.HumidityPercent = latest.HumidityPercent;
                        status.DewPointC = latest.DewPointC;
                    }
                }
            }

            return status;
        }

        public void NotifyStatusChanged(Guid cameraId)
        {
            var handlers = StatusChanged;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList().Cast<Action<Guid>>())
            {
                try
                {
                    handler(cameraId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "StatusChanged handler threw for camera {CameraId}", cameraId);
                }
            }
        }

        private void NotifySensorResolutionRejected(SensorResolutionRejectedDto rejection)
        {
            var handlers = SensorResolutionRejected;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList().Cast<Action<SensorResolutionRejectedDto>>())
            {
                try
                {
                    handler(rejection);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SensorResolutionRejected handler threw for camera {CameraId}", rejection.CameraId);
                }
            }
        }

        private void OnAlarmStopped()
        {
            foreach (var (cameraId, state) in _states)
            {
                bool hasReportedMovement;
                lock (state.Sync)
                {
                    hasReportedMovement = state.HasReportedTamper || (state.Connected && state.Latest != null && state.Latest.MotionEvents != CameraMotionEvents.None);

                    if (state.HasReportedTamper)
                    {
                        SuppressTamper(state);
                    }
                }

                if (hasReportedMovement)
                {
                    ClearMotionEvents(cameraId, state);
                }

                NotifyStatusChanged(cameraId);
            }
        }

        private void ClearMotionEvents(Guid cameraId, CameraState state)
        {
            if (_deviceCommandDispatcher.TryEnqueueCommand(cameraId, (byte)CameraCommand.ClearMotionEvents))
            {
                return;
            }

            lock (state.Sync)
            {
                state.AwaitingClear = true;
            }
        }

        private void SuppressTamper(CameraState state)
        {
            var now = DateTime.UtcNow;
            state.HasReportedTamper = false;
            state.AwaitingClear = true;
            state.AwaitingClearUntil = now + _awaitClearTimeout;
            state.SuppressTamperUntil = now + _resetGrace;
        }

        private bool PushSensorResolutionToDevice(Guid cameraId, CameraSensorResolutions sensorResolution)
        {
            var (sensorWidth, sensorHeight) = sensorResolution.GetSize();

            return _deviceCommandDispatcher.TryEnqueueConfig(
                cameraId,
                new DeviceEspConfigDto()
                {
                    ConfigurationPropertyName = nameof(CameraOnboardEditableParameters.SensorResolutionWidth),
                    Value = sensorWidth
                },
                new DeviceEspConfigDto()
                {
                    ConfigurationPropertyName = nameof(CameraOnboardEditableParameters.SensorResolutionHeight),
                    Value = sensorHeight
                });
        }

        private bool PushConfigToDevice(Guid cameraId, CameraState state)
        {
            List<DeviceEspConfigDto> config;
            lock (state.Sync)
            {
                config =
                [
                     new DeviceEspConfigDto()
                     {
                         ConfigurationPropertyName=nameof(CameraOnboardEditableParameters.CaseSensorInstalled),
                         Value=state.CaseSensorInstalled
                     },
                     new DeviceEspConfigDto()
                     {
                         ConfigurationPropertyName=nameof(CameraOnboardEditableParameters.MovementThresholdOffset),
                         Value=state.MovementThresholdOffset
                     },
                     new DeviceEspConfigDto()
                     {
                         ConfigurationPropertyName=nameof(CameraOnboardEditableParameters.RotationThresholdOffset),
                         Value=state.RotationThresholdOffset
                     }
                ];
            }

            return _deviceCommandDispatcher.TryEnqueueConfig(cameraId, config);
        }

        private async Task EnsureThresholdsLoadedAsync()
        {
            if (_thresholdsLoaded)
            {
                return;
            }

            await _thresholdsLock.WaitAsync();
            try
            {
                if (_thresholdsLoaded)
                {
                    return;
                }

                await LoadThresholdsAsync();
                _thresholdsLoaded = true;
            }
            finally
            {
                _thresholdsLock.Release();
            }
        }

        private async Task LoadThresholdsAsync()
        {
            var settings = await _systemSettingsService.GetSystemSettingsAsync();
            _thresholds = new SecurityThresholds(
                settings.SecurityMinFps,
                settings.SecurityMaxTemperatureC,
                settings.SecurityMaxHumidityPercent);
        }
    }
}
