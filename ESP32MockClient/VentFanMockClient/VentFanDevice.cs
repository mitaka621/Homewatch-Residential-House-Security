using System.Diagnostics;
using System.Text.Json;
using VentFanMockClient.Enums;
using VentFanMockClient.Models;
using VentFanMockClient.Services;
using VentFanMockClient.Simulation;

namespace VentFanMockClient;

public class VentFanDevice
{
    private const byte _messageVersion = 1;
    private const int _messageHeaderLength = 2;
    private const string _isRunningProperty = "isRunning";

    private readonly TimeSpan _loopDelay = TimeSpan.FromMilliseconds(50);
    private readonly TimeSpan _reportInterval = TimeSpan.FromSeconds(15);
    private readonly TimeSpan _changeReportInterval = TimeSpan.FromSeconds(1);
    private readonly Stopwatch _uptime = Stopwatch.StartNew();

    private readonly ServerConnection _connection;
    private readonly VentDoorController _door;
    private readonly FanSimulator _fan;
    private readonly FanJamDetector _fanJamDetector;
    private readonly TemperatureSensorSimulator _temperatureSensor;
    private readonly EventLog _eventLog;

    private volatile VentFanReport? _lastReport;
    private volatile LogEntry? _lastServerCommand;
    private volatile bool _isAlarmSounding;
    private TimeSpan _lastReportAt;
    private bool _isFanRequested;

    public VentFanDevice(
        ServerConnection connection,
        VentDoorController door,
        FanSimulator fan,
        FanJamDetector fanJamDetector,
        TemperatureSensorSimulator temperatureSensor,
        EventLog eventLog)
    {
        _connection = connection;
        _door = door;
        _fan = fan;
        _fanJamDetector = fanJamDetector;
        _temperatureSensor = temperatureSensor;
        _eventLog = eventLog;

        _door.MovementStarting += ReportDoorMovement;
    }

    public bool IsAlarmSounding => _isAlarmSounding;

    public LogEntry? LastServerCommand => _lastServerCommand;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _eventLog.Add("Powered on, looking for the closed position of the door");
        await _door.CloseAsync(cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            _fanJamDetector.Update();
            _connection.Maintain();

            await ReceiveCommandsAsync(cancellationToken);
            SendDueReport();

            await Task.Delay(_loopDelay, cancellationToken);
        }
    }

    private async Task ReceiveCommandsAsync(CancellationToken cancellationToken)
    {
        while (_connection.TryReceive(out var message))
        {
            if (!_connection.IsSessionStarted)
            {
                _connection.ConfirmSession();
                await ResumeRequestedStateAsync(cancellationToken);
            }

            if (message.Length < _messageHeaderLength || message[0] != _messageVersion)
            {
                RememberServerCommand("Unsupported message");
                continue;
            }

            await HandleCommandAsync((DeviceCommand)message[1], message[_messageHeaderLength..], cancellationToken);
        }
    }

    private async Task ResumeRequestedStateAsync(CancellationToken cancellationToken)
    {
        _eventLog.Add($"The server started the session, the last requested state is {(_isFanRequested ? "running" : "stopped")}");

        await ApplyFanStateAsync(_isFanRequested, cancellationToken);
    }

    private async Task HandleCommandAsync(DeviceCommand command, byte[] payload, CancellationToken cancellationToken)
    {
        switch (command)
        {
            case DeviceCommand.SaveNewConfiguration:
                await ApplyNewConfigurationAsync(payload, cancellationToken);
                break;
            case DeviceCommand.RunDeviceSpecificCommand when payload.Length > 0:
                RunAlarmCommand((AlarmCommand)payload[0]);
                break;
            default:
                RememberServerCommand($"Ignored command {(byte)command}");
                break;
        }
    }

    private async Task ApplyNewConfigurationAsync(byte[] payload, CancellationToken cancellationToken)
    {
        if (!TryReadIsRunning(payload, out var isRunning))
        {
            RememberServerCommand($"Ignored configuration without {_isRunningProperty}");
            return;
        }

        RememberServerCommand(isRunning ? "Start the fan" : "Stop the fan");

        _isFanRequested = isRunning;

        await ApplyFanStateAsync(isRunning, cancellationToken);
    }

    private bool TryReadIsRunning(byte[] payload, out bool isRunning)
    {
        isRunning = false;

        try
        {
            using var configuration = JsonDocument.Parse(payload);

            if (configuration.RootElement.ValueKind != JsonValueKind.Object
                || !configuration.RootElement.TryGetProperty(_isRunningProperty, out var property)
                || (property.ValueKind != JsonValueKind.True && property.ValueKind != JsonValueKind.False))
            {
                return false;
            }

            isRunning = property.GetBoolean();

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private async Task ApplyFanStateAsync(bool isRunning, CancellationToken cancellationToken)
    {
        if (!isRunning)
        {
            SetFanPowered(false);
            await _door.CloseAsync(cancellationToken);
            return;
        }

        SetFanPowered(await _door.OpenAsync(cancellationToken));
    }

    private void SetFanPowered(bool isPowered)
    {
        if (_fan.IsPowered == isPowered)
        {
            return;
        }

        _fan.SetPowered(isPowered);
        _eventLog.Add(isPowered ? "The fan is switched on" : "The fan is switched off");
    }

    private void RunAlarmCommand(AlarmCommand command)
    {
        switch (command)
        {
            case AlarmCommand.TriggerSecurityAlarm:
                _isAlarmSounding = true;
                RememberServerCommand("Sound the alarm");
                break;
            case AlarmCommand.ResetSecurityAlarm:
                _isAlarmSounding = false;
                RememberServerCommand("Silence the alarm");
                break;
            default:
                RememberServerCommand($"Ignored device specific command {(byte)command}");
                break;
        }
    }

    private void RememberServerCommand(string text)
    {
        _lastServerCommand = new LogEntry(DateTime.Now, text, false);
        _eventLog.Add($"Command from the server: {text}");
    }

    private void ReportDoorMovement()
    {
        if (_connection.IsSessionStarted)
        {
            SendReport(CreateReport());
        }
    }

    private void SendDueReport()
    {
        if (!_connection.IsSessionStarted)
        {
            return;
        }

        var report = CreateReport();
        var hasStatusChanged = _lastReport == null || !report.HasSameStatus(_lastReport);

        if (_uptime.Elapsed - _lastReportAt >= (hasStatusChanged ? _changeReportInterval : _reportInterval))
        {
            SendReport(report);
        }
    }

    private void SendReport(VentFanReport report)
    {
        _lastReportAt = _uptime.Elapsed;
        _lastReport = report;

        if (_connection.Send(report.Serialize()))
        {
            _eventLog.AddReport(report);
        }
    }

    private VentFanReport CreateReport()
    {
        return new VentFanReport
        {
            DoorState = _door.State,
            TemperatureCelsius = _temperatureSensor.MeasuredCelsius,
            RevolutionsPerMinute = _fan.RevolutionsPerMinute,
            Flags = CreateFlags(),
            UptimeSeconds = (uint)_uptime.Elapsed.TotalSeconds
        };
    }

    private ReportFlags CreateFlags()
    {
        return (_fan.IsPowered ? ReportFlags.FanRunning : ReportFlags.None)
            | (_door.IsLimitSwitchEngaged ? ReportFlags.LimitSwitchEngaged : ReportFlags.None)
            | (_isAlarmSounding ? ReportFlags.AlarmSounding : ReportFlags.None)
            | (_door.IsPositionAbnormal ? ReportFlags.DoorPositionAbnormal : ReportFlags.None)
            | (_fanJamDetector.IsJamDetected ? ReportFlags.FanJammed : ReportFlags.None);
    }
}
