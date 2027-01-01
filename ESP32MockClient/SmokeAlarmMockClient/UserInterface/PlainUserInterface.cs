using SmokeAlarmMockClient.Enums;
using SmokeAlarmMockClient.Models;
using SmokeAlarmMockClient.Services;
using System.Globalization;

namespace SmokeAlarmMockClient.UserInterface;

public class PlainUserInterface : IUserInterface
{
    private const string _commandList = "Commands: test, fire, battery, charger, raise [volts], lower [volts], report, skip, quit";

    private readonly ManualControls _manualControls;

    public PlainUserInterface(ManualControls manualControls, EventLog eventLog)
    {
        _manualControls = manualControls;

        eventLog.EntryAdded += Console.WriteLine;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine(_commandList);

        while (await Task.Run(Console.ReadLine, CancellationToken.None).WaitAsync(cancellationToken) is { } line)
        {
            var command = ParseCommand(line);

            if (command == null)
            {
                Console.WriteLine($"Unknown command \"{line}\". {_commandList}");
                continue;
            }

            if (command.Action == UserAction.Quit)
            {
                return;
            }

            _manualControls.Apply(command);
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    private UserCommand? ParseCommand(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return words switch
        {
            ["test"] => new UserCommand(UserAction.HoldTestButton),
            ["fire"] => new UserCommand(UserAction.ToggleFire),
            ["battery"] => new UserCommand(UserAction.ToggleAlarmBattery),
            ["charger"] => new UserCommand(UserAction.ToggleCharger),
            ["raise"] => new UserCommand(UserAction.ChangeDetectorBattery, 0.01m),
            ["lower"] => new UserCommand(UserAction.ChangeDetectorBattery, -0.01m),
            ["raise", var volts] when TryParseVolts(volts, out var value) => new UserCommand(UserAction.ChangeDetectorBattery, value),
            ["lower", var volts] when TryParseVolts(volts, out var value) => new UserCommand(UserAction.ChangeDetectorBattery, -value),
            ["report"] => new UserCommand(UserAction.TapDetectorButton),
            ["skip"] => new UserCommand(UserAction.SkipSleep),
            ["quit"] => new UserCommand(UserAction.Quit),
            _ => null
        };
    }

    private bool TryParseVolts(string text, out decimal volts)
    {
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out volts) && volts > 0;
    }
}
