using SmokeAlarmMockClient.Enums;
using SmokeAlarmMockClient.Models;
using SmokeAlarmMockClient.Simulation;
using System.Globalization;

namespace SmokeAlarmMockClient.Services;

public class ManualControls
{
    private readonly SmokeAlarmSimulator _smokeAlarm;
    private readonly DetectorBatterySimulator _battery;
    private readonly SmokeAlarmDetectorDevice _device;
    private readonly EventLog _eventLog;

    public ManualControls(
        SmokeAlarmSimulator smokeAlarm,
        DetectorBatterySimulator battery,
        SmokeAlarmDetectorDevice device,
        EventLog eventLog)
    {
        _smokeAlarm = smokeAlarm;
        _battery = battery;
        _device = device;
        _eventLog = eventLog;
    }

    public void Apply(UserCommand command)
    {
        switch (command.Action)
        {
            case UserAction.HoldTestButton:
                _smokeAlarm.HoldTestButton();
                _eventLog.Add("You hold the test button of the smoke alarm for 5 seconds");
                break;
            case UserAction.ToggleFire:
                _smokeAlarm.IsFireBurning = !_smokeAlarm.IsFireBurning;
                _eventLog.Add(_smokeAlarm.IsFireBurning ? "You started a fire" : "You put out the fire");
                break;
            case UserAction.ToggleAlarmBattery:
                _smokeAlarm.IsBatteryLow = !_smokeAlarm.IsBatteryLow;
                _eventLog.Add(_smokeAlarm.IsBatteryLow
                    ? "You drained the battery of the smoke alarm, it chirps every minute"
                    : "You replaced the battery of the smoke alarm");
                break;
            case UserAction.ToggleCharger:
                _battery.IsChargerConnected = !_battery.IsChargerConnected;
                _eventLog.Add(_battery.IsChargerConnected ? "You connected the charger" : "You disconnected the charger");
                break;
            case UserAction.ChangeDetectorBattery:
                ChangeDetectorBattery(command.Volts);
                break;
            case UserAction.TapDetectorButton:
                Wake(WakeReason.Button, "You tapped the button of the detector");
                break;
            case UserAction.SkipSleep:
                Wake(WakeReason.Timer, "You skipped to the next scheduled check");
                break;
        }
    }

    private void ChangeDetectorBattery(decimal volts)
    {
        _battery.Change(volts);
        _eventLog.Add(string.Create(
            CultureInfo.InvariantCulture,
            $"You {(volts > 0 ? "raised" : "lowered")} the detector battery to {_battery.Volts:0.00} volts, {_battery.Percent:0} percent"));
    }

    private void Wake(WakeReason reason, string text)
    {
        _eventLog.Add(_device.TryWake(reason) ? text : "The detector is already awake");
    }
}
