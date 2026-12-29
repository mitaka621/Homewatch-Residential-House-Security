using System.Globalization;
using VentFanMockClient.Enums;
using VentFanMockClient.Models;
using VentFanMockClient.Simulation;

namespace VentFanMockClient.Services;

public class ManualControls
{
    private readonly VentDoorMechanism _doorMechanism;
    private readonly FanSimulator _fan;
    private readonly TemperatureSensorSimulator _temperatureSensor;
    private readonly EventLog _eventLog;

    public ManualControls(
        VentDoorMechanism doorMechanism,
        FanSimulator fan,
        TemperatureSensorSimulator temperatureSensor,
        EventLog eventLog)
    {
        _doorMechanism = doorMechanism;
        _fan = fan;
        _temperatureSensor = temperatureSensor;
        _eventLog = eventLog;
    }

    public void Apply(UserCommand command)
    {
        switch (command.Action)
        {
            case UserAction.ChangeTemperature:
                ChangeTemperature(command.Degrees);
                break;
            case UserAction.ToggleDoorJam:
                _doorMechanism.IsJammed = !_doorMechanism.IsJammed;
                _eventLog.Add(_doorMechanism.IsJammed ? "You jammed the door" : "You released the door");
                break;
            case UserAction.ToggleFanJam:
                _fan.IsJammed = !_fan.IsJammed;
                _eventLog.Add(_fan.IsJammed ? "You jammed the fan" : "You released the fan");
                break;
            case UserAction.ToggleSensorFailure:
                _temperatureSensor.IsBroken = !_temperatureSensor.IsBroken;
                _eventLog.Add(_temperatureSensor.IsBroken ? "You broke the temperature sensor" : "You repaired the temperature sensor");
                break;
        }
    }

    private void ChangeTemperature(decimal degrees)
    {
        _temperatureSensor.Change(degrees);
        _eventLog.Add(string.Create(
            CultureInfo.InvariantCulture,
            $"You {(degrees > 0 ? "raised" : "lowered")} the temperature to {_temperatureSensor.ActualCelsius:0.0} degrees"));
    }
}
