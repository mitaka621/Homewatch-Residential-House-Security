using System.Globalization;
using VentFanMockClient.Enums;
using VentFanMockClient.Models;
using VentFanMockClient.Services;

namespace VentFanMockClient.UserInterface;

public class PlainUserInterface : IUserInterface
{
    private const string _commandList = "Commands: raise [degrees], lower [degrees], door, fan, sensor, quit";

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
            ["raise"] => new UserCommand(UserAction.ChangeTemperature, 1),
            ["lower"] => new UserCommand(UserAction.ChangeTemperature, -1),
            ["raise", var degrees] when TryParseDegrees(degrees, out var value) => new UserCommand(UserAction.ChangeTemperature, value),
            ["lower", var degrees] when TryParseDegrees(degrees, out var value) => new UserCommand(UserAction.ChangeTemperature, -value),
            ["door"] => new UserCommand(UserAction.ToggleDoorJam),
            ["fan"] => new UserCommand(UserAction.ToggleFanJam),
            ["sensor"] => new UserCommand(UserAction.ToggleSensorFailure),
            ["quit"] => new UserCommand(UserAction.Quit),
            _ => null
        };
    }

    private bool TryParseDegrees(string text, out decimal degrees)
    {
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out degrees) && degrees > 0;
    }
}
