using SmokeAlarmMockClient.Configuration;
using SmokeAlarmMockClient.Enums;
using SmokeAlarmMockClient.Models;
using SmokeAlarmMockClient.Services;
using SmokeAlarmMockClient.Simulation;

namespace SmokeAlarmMockClient;

public class SmokeAlarmDetectorDevice
{
    private readonly TimeSpan _loopDelay = TimeSpan.FromMilliseconds(50);
    private readonly TimeSpan _sleepDuration = TimeSpan.FromMinutes(30);
    private readonly TimeSpan _activeAlarmSleepDuration = TimeSpan.FromSeconds(60);
    private readonly TimeSpan _welfareInterval = TimeSpan.FromDays(1);

    private readonly ServerConnection _connection;
    private readonly DetectorConfiguration _configuration;
    private readonly SmokeAlarmSimulator _smokeAlarm;
    private readonly AlarmListener _alarmListener;
    private readonly DetectorBatterySimulator _battery;
    private readonly EventLog _eventLog;

    private volatile DetectorActivity _activity = DetectorActivity.Starting;
    private volatile TaskCompletionSource<WakeReason>? _requestedWake;
    private volatile LogEntry? _lastReport;
    private volatile bool _isAlarmActive;
    private TimeSpan _timeSinceReport;
    private uint _bootCount;

    public SmokeAlarmDetectorDevice(
        ServerConnection connection,
        DetectorConfiguration configuration,
        SmokeAlarmSimulator smokeAlarm,
        AlarmListener alarmListener,
        DetectorBatterySimulator battery,
        EventLog eventLog)
    {
        _connection = connection;
        _configuration = configuration;
        _smokeAlarm = smokeAlarm;
        _alarmListener = alarmListener;
        _battery = battery;
        _eventLog = eventLog;
    }

    public DetectorActivity Activity => _activity;

    public bool IsAlarmActive => _isAlarmActive;

    public LogEntry? LastReport => _lastReport;

    public DateTime WakesAt { get; private set; } = DateTime.UtcNow;

    private bool IsCharging => _battery.ChargeSenseVolts >= _configuration.ChargeSenseThresholdVolts;

    public bool TryWake(WakeReason reason)
    {
        return _requestedWake?.TrySetResult(reason) ?? false;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await StartAsync(cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            var wakeReason = await SleepAsync(cancellationToken);
            _bootCount++;

            await HandleWakeAsync(wakeReason, cancellationToken);
        }
    }

    private async Task StartAsync(CancellationToken cancellationToken)
    {
        _eventLog.Add("The detector started");
        _bootCount = 1;
        _timeSinceReport = TimeSpan.Zero;
        _isAlarmActive = false;

        await ReportAsync(GetIdleEvent(), 0, cancellationToken);
    }

    private async Task<WakeReason> SleepAsync(CancellationToken cancellationToken)
    {
        var duration = _isAlarmActive ? _activeAlarmSleepDuration : _sleepDuration;
        var requestedWake = new TaskCompletionSource<WakeReason>(TaskCreationOptions.RunContinuationsAsynchronously);

        _timeSinceReport += duration;
        WakesAt = DateTime.UtcNow + duration;
        _requestedWake = requestedWake;
        _activity = DetectorActivity.Sleeping;

        try
        {
            while (true)
            {
                if (requestedWake.Task.IsCompleted)
                {
                    return await requestedWake.Task;
                }

                if (!_isAlarmActive && _smokeAlarm.IsBeeping)
                {
                    return WakeReason.AlarmSound;
                }

                if (DateTime.UtcNow >= WakesAt)
                {
                    return WakeReason.Timer;
                }

                await Task.Delay(_loopDelay, cancellationToken);
            }
        }
        finally
        {
            _requestedWake = null;
        }
    }

    private async Task HandleWakeAsync(WakeReason wakeReason, CancellationToken cancellationToken)
    {
        switch (wakeReason)
        {
            case WakeReason.AlarmSound:
            case WakeReason.Timer when _isAlarmActive:
                await ListenAsync(cancellationToken);
                break;
            case WakeReason.Button:
                await ReportAsync(GetIdleEvent(), 0, cancellationToken);
                break;
            case WakeReason.Timer when IsCharging:
                await ReportAsync(DetectorEvent.BatteryCharging, 0, cancellationToken);
                break;
            case WakeReason.Timer when _timeSinceReport >= _welfareInterval:
                await ReportAsync(DetectorEvent.BatteryWelfare, 0, cancellationToken);
                break;
            default:
                _eventLog.Add("Nothing to report");
                break;
        }
    }

    private async Task ListenAsync(CancellationToken cancellationToken)
    {
        _activity = DetectorActivity.Listening;

        var beepCount = await _alarmListener.CountBeepsAsync(cancellationToken);
        var detectedEvent = _alarmListener.Classify(beepCount);

        _isAlarmActive = detectedEvent == DetectorEvent.FireAlarm;
        _eventLog.Add($"The detector heard {beepCount} {(beepCount == 1 ? "beep" : "beeps")}");

        await ReportAsync(detectedEvent == DetectorEvent.None ? GetIdleEvent() : detectedEvent, beepCount, cancellationToken);
    }

    private async Task ReportAsync(DetectorEvent detectorEvent, int beepCount, CancellationToken cancellationToken)
    {
        _activity = DetectorActivity.Reporting;

        var report = CreateReport(detectorEvent, beepCount);

        switch (await _connection.DeliverAsync(report, cancellationToken))
        {
            case DeliveryResult.Acknowledged:
                _timeSinceReport = TimeSpan.Zero;
                _lastReport = new LogEntry(DateTime.Now, detectorEvent.ToString());
                break;
            case DeliveryResult.ConfigurationChanged:
                await StartAsync(cancellationToken);
                break;
        }
    }

    private SmokeAlarmReport CreateReport(DetectorEvent detectorEvent, int beepCount)
    {
        return new SmokeAlarmReport
        {
            Event = detectorEvent,
            BatteryPercent = _battery.Percent,
            BatteryVolts = _battery.Volts,
            Flags = CreateFlags(),
            BootCount = _bootCount,
            BeepCount = beepCount,
            ChargeSenseVolts = _battery.ChargeSenseVolts,
            ChargeSenseThresholdVolts = _configuration.ChargeSenseThresholdVolts
        };
    }

    private ReportFlags CreateFlags()
    {
        return (IsCharging ? ReportFlags.Charging : ReportFlags.None)
            | (_isAlarmActive ? ReportFlags.AlarmSounding : ReportFlags.None);
    }

    private DetectorEvent GetIdleEvent()
    {
        return IsCharging ? DetectorEvent.BatteryCharging : DetectorEvent.None;
    }
}
