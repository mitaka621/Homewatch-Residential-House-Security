using VentFanMockClient.Services;

namespace VentFanMockClient.Simulation;

public class FanJamDetector
{
    private readonly TimeSpan _detectionDuration = TimeSpan.FromSeconds(5);
    private readonly FanSimulator _fan;
    private readonly EventLog _eventLog;

    private volatile bool _isJamDetected;

    public FanJamDetector(FanSimulator fan, EventLog eventLog)
    {
        _fan = fan;
        _eventLog = eventLog;
    }

    public bool IsJamDetected => _isJamDetected;

    public void Update()
    {
        if (!_fan.IsPowered)
        {
            return;
        }

        var poweredDuration = _fan.PoweredDuration;
        var standstillDuration = _fan.StandstillDuration;

        if (poweredDuration >= _detectionDuration && standstillDuration >= _detectionDuration)
        {
            SetJamDetected(true);
            return;
        }

        if (standstillDuration < poweredDuration)
        {
            SetJamDetected(false);
        }
    }

    private void SetJamDetected(bool isJamDetected)
    {
        if (_isJamDetected == isJamDetected)
        {
            return;
        }

        _isJamDetected = isJamDetected;
        _eventLog.Add(isJamDetected
            ? "The fan is powered but does not turn, the device reports a jam"
            : "The fan turns again, the device reports no jam");
    }
}
