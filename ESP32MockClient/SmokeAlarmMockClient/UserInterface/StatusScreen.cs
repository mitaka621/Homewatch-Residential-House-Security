using SmokeAlarmMockClient.Enums;
using SmokeAlarmMockClient.Models;
using SmokeAlarmMockClient.Services;
using SmokeAlarmMockClient.Simulation;
using System.Globalization;

namespace SmokeAlarmMockClient.UserInterface;

public class StatusScreen
{
    private const int _labelWidth = 18;
    private const ConsoleColor _normalColor = ConsoleColor.Gray;
    private const ConsoleColor _titleColor = ConsoleColor.White;
    private const ConsoleColor _goodColor = ConsoleColor.Green;
    private const ConsoleColor _busyColor = ConsoleColor.Yellow;
    private const ConsoleColor _problemColor = ConsoleColor.Red;
    private const ConsoleColor _hintColor = ConsoleColor.DarkGray;

    private readonly Guid _deviceId;
    private readonly SmokeAlarmDetectorDevice _device;
    private readonly ServerConnection _connection;
    private readonly SmokeAlarmSimulator _smokeAlarm;
    private readonly DetectorBatterySimulator _battery;
    private readonly EventLog _eventLog;

    private List<ScreenLine> _drawnLines = [];
    private int _windowWidth;
    private int _windowHeight;

    public StatusScreen(
        Guid deviceId,
        SmokeAlarmDetectorDevice device,
        ServerConnection connection,
        SmokeAlarmSimulator smokeAlarm,
        DetectorBatterySimulator battery,
        EventLog eventLog)
    {
        _deviceId = deviceId;
        _device = device;
        _connection = connection;
        _smokeAlarm = smokeAlarm;
        _battery = battery;
        _eventLog = eventLog;
    }

    public void Draw()
    {
        try
        {
            ClearAfterResize();
            DrawChangedLines(CreateLines());
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException || exception is IOException)
        {
            _windowWidth = 0;
        }
    }

    public void Close()
    {
        Console.ResetColor();
        Console.Clear();
        Console.CursorVisible = true;
    }

    private void ClearAfterResize()
    {
        if (_windowWidth == Console.WindowWidth && _windowHeight == Console.WindowHeight)
        {
            return;
        }

        _windowWidth = Console.WindowWidth;
        _windowHeight = Console.WindowHeight;
        _drawnLines = [];

        Console.ResetColor();
        Console.Clear();
        Console.CursorVisible = false;
    }

    private void DrawChangedLines(List<ScreenLine> lines)
    {
        for (var index = 0; index < Math.Max(lines.Count, _drawnLines.Count); index++)
        {
            var line = index < lines.Count ? lines[index] : new ScreenLine(string.Empty, _normalColor);

            if (index < _drawnLines.Count && _drawnLines[index] == line)
            {
                continue;
            }

            Console.SetCursorPosition(0, index);
            Console.ForegroundColor = line.Color;
            Console.Write(line.Text.PadRight(_windowWidth - 1));
        }

        _drawnLines = lines;
    }

    private List<ScreenLine> CreateLines()
    {
        List<ScreenLine> lines =
        [
            new($"Smoke alarm mock client: {_deviceId}", _titleColor),
            Empty(),
            DescribeDetector(),
            DescribeSmokeAlarm(),
            DescribeAlarmBattery(),
            DescribeDetectorBattery(),
            DescribeCharger(),
            CreateLine("Last report", _device.LastReport?.ToString() ?? "none", _normalColor),
            CreateLine("Last command", _connection.LastServerCommand?.ToString() ?? "none", _normalColor),
            Empty(),
            new("T                  hold the test button of the smoke alarm", _hintColor),
            new("F                  start or put out a fire", _hintColor),
            new("B                  drain or replace the battery of the smoke alarm", _hintColor),
            new("C                  connect or disconnect the charger of the detector", _hintColor),
            new("Up, Down           detector battery by 0.01 volts", _hintColor),
            new("Page Up, Page Down detector battery by 0.1 volts", _hintColor),
            new("R                  tap the button of the detector to report now", _hintColor),
            new("S                  skip the sleep of the detector", _hintColor),
            new("Q                  quit", _hintColor),
            Empty(),
            new("Latest events", _titleColor)
        ];

        var visibleLines = Math.Max(0, _windowHeight - 1);
        lines.AddRange(_eventLog
            .GetLatest(Math.Max(0, visibleLines - lines.Count))
            .Select(entry => new ScreenLine(entry.ToString(), _normalColor)));

        return lines.Take(visibleLines).Select(Shorten).ToList();
    }

    private ScreenLine DescribeDetector()
    {
        return _device.Activity switch
        {
            DetectorActivity.Starting => CreateLine("Detector", "starting", _busyColor),
            DetectorActivity.Listening => CreateLine("Detector", "listening to the smoke alarm", _busyColor),
            DetectorActivity.Reporting => CreateLine("Detector", "reporting to the server", _busyColor),
            _ when _device.IsAlarmActive => CreateLine("Detector", $"waiting for the alarm to stop, listens again in {GetTimeToWake()}", _problemColor),
            _ => CreateLine("Detector", $"asleep, next check in {GetTimeToWake()}", _goodColor)
        };
    }

    private ScreenLine DescribeSmokeAlarm()
    {
        if (_smokeAlarm.IsFireBurning)
        {
            return CreateLine("Smoke alarm", "sounding because of the fire", _problemColor);
        }

        return _smokeAlarm.IsTestButtonHeld
            ? CreateLine("Smoke alarm", "sounding because you hold the test button", _busyColor)
            : CreateLine("Smoke alarm", "silent", _normalColor);
    }

    private ScreenLine DescribeAlarmBattery()
    {
        return _smokeAlarm.IsBatteryLow
            ? CreateLine("Alarm battery", "low, chirps every minute", _problemColor)
            : CreateLine("Alarm battery", "good", _normalColor);
    }

    private ScreenLine DescribeDetectorBattery()
    {
        return CreateLine(
            "Detector battery",
            string.Create(CultureInfo.InvariantCulture, $"{_battery.Percent:0} percent, {_battery.Volts:0.00} volts"),
            _normalColor);
    }

    private ScreenLine DescribeCharger()
    {
        return _battery.IsChargerConnected
            ? CreateLine("Charger", "connected", _goodColor)
            : CreateLine("Charger", "disconnected", _normalColor);
    }

    private string GetTimeToWake()
    {
        var remaining = _device.WakesAt - DateTime.UtcNow;

        return (remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero).ToString(@"mm\:ss");
    }

    private ScreenLine CreateLine(string label, string text, ConsoleColor color)
    {
        return new ScreenLine(label.PadRight(_labelWidth) + text, color);
    }

    private ScreenLine Empty()
    {
        return new ScreenLine(string.Empty, _normalColor);
    }

    private ScreenLine Shorten(ScreenLine line)
    {
        var maximumLength = Math.Max(0, _windowWidth - 1);

        return line.Text.Length <= maximumLength ? line : line with { Text = line.Text[..maximumLength] };
    }
}
