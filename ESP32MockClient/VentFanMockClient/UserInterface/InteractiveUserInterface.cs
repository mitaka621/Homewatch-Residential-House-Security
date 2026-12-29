using VentFanMockClient.Enums;
using VentFanMockClient.Models;
using VentFanMockClient.Services;

namespace VentFanMockClient.UserInterface;

public class InteractiveUserInterface : IUserInterface
{
    private readonly TimeSpan _refreshInterval = TimeSpan.FromMilliseconds(50);
    private readonly ManualControls _manualControls;
    private readonly StatusScreen _statusScreen;

    public InteractiveUserInterface(ManualControls manualControls, StatusScreen statusScreen)
    {
        _manualControls = manualControls;
        _statusScreen = statusScreen;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (ApplyPressedKeys())
            {
                _statusScreen.Draw();

                await Task.Delay(_refreshInterval, cancellationToken);
            }
        }
        finally
        {
            _statusScreen.Close();
        }
    }

    private bool ApplyPressedKeys()
    {
        while (Console.KeyAvailable)
        {
            var command = GetCommand(Console.ReadKey(true).Key);

            if (command?.Action == UserAction.Quit)
            {
                return false;
            }

            if (command != null)
            {
                _manualControls.Apply(command);
            }
        }

        return true;
    }

    private UserCommand? GetCommand(ConsoleKey key)
    {
        return key switch
        {
            ConsoleKey.UpArrow => new UserCommand(UserAction.ChangeTemperature, 1),
            ConsoleKey.DownArrow => new UserCommand(UserAction.ChangeTemperature, -1),
            ConsoleKey.RightArrow => new UserCommand(UserAction.ChangeTemperature, 0.1m),
            ConsoleKey.LeftArrow => new UserCommand(UserAction.ChangeTemperature, -0.1m),
            ConsoleKey.PageUp => new UserCommand(UserAction.ChangeTemperature, 5),
            ConsoleKey.PageDown => new UserCommand(UserAction.ChangeTemperature, -5),
            ConsoleKey.D => new UserCommand(UserAction.ToggleDoorJam),
            ConsoleKey.F => new UserCommand(UserAction.ToggleFanJam),
            ConsoleKey.S => new UserCommand(UserAction.ToggleSensorFailure),
            ConsoleKey.Q => new UserCommand(UserAction.Quit),
            _ => null
        };
    }
}
