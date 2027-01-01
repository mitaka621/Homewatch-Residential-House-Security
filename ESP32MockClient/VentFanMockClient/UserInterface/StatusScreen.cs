using System.Globalization;
using VentFanMockClient.Enums;
using VentFanMockClient.Models;
using VentFanMockClient.Services;
using VentFanMockClient.Simulation;

namespace VentFanMockClient.UserInterface;

public class StatusScreen
{
    private const int _labelWidth = 16;
    private const ConsoleColor _normalColor = ConsoleColor.Gray;
    private const ConsoleColor _titleColor = ConsoleColor.White;
    private const ConsoleColor _goodColor = ConsoleColor.Green;
    private const ConsoleColor _busyColor = ConsoleColor.Yellow;
    private const ConsoleColor _problemColor = ConsoleColor.Red;
    private const ConsoleColor _hintColor = ConsoleColor.DarkGray;

    private readonly Guid _deviceId;
    private readonly VentFanDevice _device;
    private readonly ServerConnection _connection;
    private readonly VentDoorController _door;
    private readonly VentDoorMechanism _doorMechanism;
    private readonly FanSimulator _fan;
    private readonly FanJamDetector _fanJamDetector;
    private readonly TemperatureSensorSimulator _temperatureSensor;
    private readonly EventLog _eventLog;

    private List<ScreenLine> _drawnLines = [];
    private int _windowWidth;
    private int _windowHeight;

    public StatusScreen(
        Guid deviceId,
        VentFanDevice device,
        ServerConnection connection,
        VentDoorController door,
        VentDoorMechanism doorMechanism,
        FanSimulator fan,
        FanJamDetector fanJamDetector,
        TemperatureSensorSimulator temperatureSensor,
        EventLog eventLog)
    {
        _deviceId = deviceId;
        _device = device;
        _connection = connection;
        _door = door;
        _doorMechanism = doorMechanism;
        _fan = fan;
        _fanJamDetector = fanJamDetector;
        _temperatureSensor = temperatureSensor;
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
            //the window became smaller while drawing, the next drawing starts from an empty screen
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
            new($"Vent fan mock client: {_deviceId}", _titleColor),
            Empty(),
            DescribeConnection(),
            DescribeTemperature(),
            DescribeDoor(),
            DescribeFan(),
            DescribeJams(),
            DescribeAlarm(),
            DescribeLastCommand(),
            Empty(),
            new("Up, Down           temperature by 1 degree", _hintColor),
            new("Right, Left        temperature by 0.1 degrees", _hintColor),
            new("Page Up, Page Down temperature by 5 degrees", _hintColor),
            new("D                  jam or release the door", _hintColor),
            new("F                  jam or release the fan", _hintColor),
            new("S                  break or repair the temperature sensor", _hintColor),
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

    private ScreenLine DescribeConnection()
    {
        return _connection.State switch
        {
            ConnectionState.Connected => CreateLine("Connection", "connected", _goodColor),
            ConnectionState.WaitingForServer => CreateLine("Connection", "waiting for the server to start the session", _busyColor),
            ConnectionState.Connecting => CreateLine("Connection", "connecting", _busyColor),
            _ => CreateLine("Connection", $"not connected, next attempt in {GetSecondsToNextAttempt()} seconds", _problemColor)
        };
    }

    private ScreenLine DescribeTemperature()
    {
        var degrees = string.Create(CultureInfo.InvariantCulture, $"{_temperatureSensor.ActualCelsius:0.0} degrees Celsius");

        return _temperatureSensor.IsBroken
            ? CreateLine("Temperature", $"{degrees}, but the sensor is broken and reports nothing", _problemColor)
            : CreateLine("Temperature", degrees, _normalColor);
    }

    private ScreenLine DescribeDoor()
    {
        var state = _door.State;
        var limitSwitch = _door.IsLimitSwitchEngaged ? "limit switch pressed" : "limit switch released";
        var description = $"{state.ToString().ToLowerInvariant()}, {_doorMechanism.OpenedPart * 100:0} percent open, {limitSwitch}";

        if (_door.IsPositionAbnormal)
        {
            return CreateLine("Door", $"{description}, position abnormal", _problemColor);
        }

        return CreateLine("Door", description, (state == DoorState.Opening || state == DoorState.Closing) ? _busyColor : _normalColor);
    }

    private ScreenLine DescribeFan()
    {
        var description = $"{(_fan.IsPowered ? "on" : "off")}, {_fan.RevolutionsPerMinute} revolutions per minute";

        return _fanJamDetector.IsJamDetected
            ? CreateLine("Fan", $"{description}, jam reported", _problemColor)
            : CreateLine("Fan", description, _normalColor);
    }

    private ScreenLine DescribeJams()
    {
        return (_doorMechanism.IsJammed, _fan.IsJammed) switch
        {
            (true, true) => CreateLine("Jammed by you", "door and fan", _problemColor),
            (true, false) => CreateLine("Jammed by you", "door", _problemColor),
            (false, true) => CreateLine("Jammed by you", "fan", _problemColor),
            _ => CreateLine("Jammed by you", "nothing", _normalColor)
        };
    }

    private ScreenLine DescribeAlarm()
    {
        return _device.IsAlarmSounding
            ? CreateLine("Alarm", "sounding", _problemColor)
            : CreateLine("Alarm", "silent", _normalColor);
    }

    private ScreenLine DescribeLastCommand()
    {
        return CreateLine("Last command", _device.LastServerCommand?.ToString() ?? "none", _normalColor);
    }

    private int GetSecondsToNextAttempt()
    {
        return (int)Math.Ceiling(Math.Max(0, (_connection.NextAttemptAt - DateTime.UtcNow).TotalSeconds));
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
