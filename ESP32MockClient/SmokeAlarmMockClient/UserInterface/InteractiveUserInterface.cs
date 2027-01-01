using SmokeAlarmMockClient.Enums;
using SmokeAlarmMockClient.Models;
using SmokeAlarmMockClient.Services;

namespace SmokeAlarmMockClient.UserInterface;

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
            ConsoleKey.T => new UserCommand(UserAction.HoldTestButton),
            ConsoleKey.F => new UserCommand(UserAction.ToggleFire),
            ConsoleKey.B => new UserCommand(UserAction.ToggleAlarmBattery),
            ConsoleKey.C => new UserCommand(UserAction.ToggleCharger),
            ConsoleKey.UpArrow => new UserCommand(UserAction.ChangeDetectorBattery, 0.01m),
            ConsoleKey.DownArrow => new UserCommand(UserAction.ChangeDetectorBattery, -0.01m),
            ConsoleKey.PageUp => new UserCommand(UserAction.ChangeDetectorBattery, 0.1m),
            ConsoleKey.PageDown => new UserCommand(UserAction.ChangeDetectorBattery, -0.1m),
            ConsoleKey.R => new UserCommand(UserAction.TapDetectorButton),
            ConsoleKey.S => new UserCommand(UserAction.SkipSleep),
            ConsoleKey.Q => new UserCommand(UserAction.Quit),
            _ => null
        };
    }
}
