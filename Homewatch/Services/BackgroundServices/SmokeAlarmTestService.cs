using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.NotificationDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace Homewatch.Core.BackgroundServices
{
    public class SmokeAlarmTestService : BackgroundService, ISmokeAlarmTestService
    {
        private readonly TimeSpan _maximumIdleTime = TimeSpan.FromMinutes(30);
        private readonly TimeSpan _repeatedReportPeriod = TimeSpan.FromSeconds(45);
        private readonly TimeSpan _reminderCheckInterval = TimeSpan.FromHours(1);
        private readonly TimeSpan _reminderRepeatPeriod = TimeSpan.FromDays(7);

        private readonly ISmokeAlarmRepository _smokeAlarmRepository;
        private readonly ISmokeAlarmDetectorConfigurationRepository _smokeAlarmDetectorConfigurationRepository;
        private readonly ISmokeAlarmTelemetryRepository _smokeAlarmTelemetryRepository;
        private readonly INotificationsService _notificationsService;
        private readonly ILogger<SmokeAlarmTestService> _logger;

        private readonly object _testLock = new();
        private readonly SemaphoreSlim _reminderLock = new(1, 1);
        private readonly Timer _idleTimer;

        private volatile SmokeAlarmTestDto? _latestTest;

        public event Action? OnTestChanged;

        public SmokeAlarmTestDto? LatestTest => _latestTest;

        public SmokeAlarmTestService(
            ISmokeAlarmRepository smokeAlarmRepository,
            ISmokeAlarmDetectorConfigurationRepository smokeAlarmDetectorConfigurationRepository,
            ISmokeAlarmTelemetryRepository smokeAlarmTelemetryRepository,
            INotificationsService notificationsService,
            ILogger<SmokeAlarmTestService> logger)
        {
            _smokeAlarmRepository = smokeAlarmRepository;
            _smokeAlarmDetectorConfigurationRepository = smokeAlarmDetectorConfigurationRepository;
            _smokeAlarmTelemetryRepository = smokeAlarmTelemetryRepository;
            _notificationsService = notificationsService;
            _logger = logger;
            _idleTimer = new Timer(_ => _ = EndTestAsync("it was idle for too long"));
        }

        public async Task<bool> StartTestAsync(string userName)
        {
            var alarms = await _smokeAlarmRepository.GetSmokeAlarmOverviewsAsync();

            if (alarms.Count == 0 || alarms.Any(x => x.LatestTelemetry?.IsFire() == true))
            {
                return false;
            }

            lock (_testLock)
            {
                if (_latestTest?.IsRunning == true)
                {
                    return false;
                }

                _latestTest = new SmokeAlarmTestDto
                {
                    PassedTimes = alarms.ToDictionary(x => x.DeviceId, _ => (DateTime?)null),
                    TimesOutAt = DateTime.UtcNow + _maximumIdleTime
                };
                _idleTimer.Change(_maximumIdleTime, Timeout.InfiniteTimeSpan);
            }

            _logger.LogInformation("{UserName} started a test of {Count} smoke alarms", userName, alarms.Count);
            NotifyTestChanged();

            return true;
        }

        public Task StopTestAsync(string userName)
        {
            return EndTestAsync($"{userName} stopped it");
        }

        public async Task<bool> TryPassAsync(Guid deviceId)
        {
            var passedAt = DateTime.UtcNow;
            SmokeAlarmTestDto test;

            lock (_testLock)
            {
                if (_latestTest == null || !_latestTest.PassedTimes.TryGetValue(deviceId, out var previousPassedAt))
                {
                    return false;
                }

                if (previousPassedAt != null)
                {
                    return passedAt - previousPassedAt < _repeatedReportPeriod;
                }

                if (!_latestTest.IsRunning)
                {
                    return false;
                }

                var passedTimes = new Dictionary<Guid, DateTime?>(_latestTest.PassedTimes) { [deviceId] = passedAt };

                _latestTest = test = _latestTest with
                {
                    PassedTimes = passedTimes,
                    TimesOutAt = passedAt + _maximumIdleTime,
                    EndedAt = passedTimes.Values.All(x => x != null) ? passedAt : null
                };
                _idleTimer.Change(test.IsRunning ? _maximumIdleTime : Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            }

            await SavePassedAlarmAsync(deviceId, passedAt);

            if (!test.IsRunning)
            {
                await SaveResultAsync(test);
            }

            NotifyTestChanged();

            return true;
        }

        public Task<SmokeAlarmTestInterval> GetTestIntervalAsync()
        {
            return _smokeAlarmDetectorConfigurationRepository.GetTestIntervalAsync();
        }

        public async Task<bool> SetTestIntervalAsync(SmokeAlarmTestInterval testInterval)
        {
            if (!Enum.IsDefined(testInterval) || !await _smokeAlarmDetectorConfigurationRepository.SetTestIntervalAsync(testInterval))
            {
                return false;
            }

            await RefreshReminderAsync();

            return true;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(_reminderCheckInterval);

            do
            {
                try
                {
                    await RefreshReminderAsync();
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "The smoke alarm test reminder check failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task EndTestAsync(string reason)
        {
            SmokeAlarmTestDto test;

            lock (_testLock)
            {
                if (_latestTest?.IsRunning != true)
                {
                    return;
                }

                _latestTest = test = _latestTest with { EndedAt = DateTime.UtcNow };
                _idleTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            }

            _logger.LogInformation("The smoke alarm test ended, because {Reason}", reason);
            await SaveResultAsync(test);
            NotifyTestChanged();
        }

        private async Task SavePassedAlarmAsync(Guid deviceId, DateTime passedAt)
        {
            try
            {
                await _smokeAlarmDetectorConfigurationRepository.SetLastTestedAtAsync(deviceId, passedAt);
                await RefreshReminderAsync();
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to save the passed test of smoke alarm {DeviceId}", deviceId);
            }
        }

        private async Task SaveResultAsync(SmokeAlarmTestDto test)
        {
            try
            {
                await _smokeAlarmTelemetryRepository.AddEventAsync(new SmokeAlarmEventDto
                {
                    EventType = test.PassedCount == test.PassedTimes.Count ? SmokeAlarmEventType.TestPassed : SmokeAlarmEventType.TestFailed,
                    LoggedTimeUTC = DateTime.UtcNow,
                    SoundedAlarmCount = test.PassedCount,
                    TestedAlarmCount = test.PassedTimes.Count
                });
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to save the result of the smoke alarm test");
            }
        }

        private void NotifyTestChanged()
        {
            foreach (var handler in OnTestChanged?.GetInvocationList().Cast<Action>() ?? [])
            {
                try
                {
                    handler();
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Smoke alarm test handler failed");
                }
            }
        }

        private async Task RefreshReminderAsync()
        {
            await _reminderLock.WaitAsync();

            try
            {
                var alarms = await _smokeAlarmRepository.GetSmokeAlarmOverviewsAsync();
                var reminderSentAt = alarms.Max(x => x.TestReminderSentAt);

                if (!alarms.Any(x => x.NextTestTime <= DateTime.UtcNow))
                {
                    if (reminderSentAt != null)
                    {
                        await _notificationsService.DismissAllNotificationsOnTopicAsync(CreateReminder());
                        await _smokeAlarmDetectorConfigurationRepository.SetTestReminderSentAtAsync(null);
                    }

                    return;
                }

                if (reminderSentAt == null || DateTime.UtcNow - reminderSentAt >= _reminderRepeatPeriod)
                {
                    await _notificationsService.PushNotificationToAllUsersAsync(CreateReminder());
                    await _smokeAlarmDetectorConfigurationRepository.SetTestReminderSentAtAsync(DateTime.UtcNow);
                }
            }
            finally
            {
                _reminderLock.Release();
            }
        }

        private CreateNotificationDto CreateReminder()
        {
            return new CreateNotificationDto
            {
                Name = "Time to test the smoke alarms",
                Description = "Open the Smoke Alarms page, press Begin test and hold the test button of each alarm.",
                Icon = Icons.Material.Filled.NotificationImportant,
                IconColor = Color.Warning,
                IsUnique = true,
                NotificationType = NotificationType.System,
                RelativeRedirectUrl = AppRoutes.SmokeAlarms
            };
        }
    }
}
