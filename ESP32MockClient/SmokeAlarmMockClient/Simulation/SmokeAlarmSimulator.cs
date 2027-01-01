namespace SmokeAlarmMockClient.Simulation;

public class SmokeAlarmSimulator
{
    private const int _beepMilliseconds = 253;
    private const int _beepPeriodMilliseconds = 337;
    private const int _chirpPeriodMilliseconds = 60000;
    private const int _testButtonHoldMilliseconds = 5000;

    private readonly Lock _lock = new();

    private bool _isFireBurning;
    private bool _isBatteryLow;
    private long _batteryLowSince;
    private long _testButtonReleasedAt;

    public bool IsFireBurning
    {
        get
        {
            lock (_lock)
            {
                return _isFireBurning;
            }
        }
        set
        {
            lock (_lock)
            {
                _isFireBurning = value;
            }
        }
    }

    public bool IsBatteryLow
    {
        get
        {
            lock (_lock)
            {
                return _isBatteryLow;
            }
        }
        set
        {
            lock (_lock)
            {
                _isBatteryLow = value;
                _batteryLowSince = Environment.TickCount64;
            }
        }
    }

    public bool IsTestButtonHeld
    {
        get
        {
            lock (_lock)
            {
                return Environment.TickCount64 < _testButtonReleasedAt;
            }
        }
    }

    public bool IsBeeping
    {
        get
        {
            lock (_lock)
            {
                var now = Environment.TickCount64;

                if (_isFireBurning || now < _testButtonReleasedAt)
                {
                    return now % _beepPeriodMilliseconds < _beepMilliseconds;
                }

                return _isBatteryLow && (now - _batteryLowSince) % _chirpPeriodMilliseconds < _beepMilliseconds;
            }
        }
    }

    public void HoldTestButton()
    {
        lock (_lock)
        {
            _testButtonReleasedAt = Environment.TickCount64 + _testButtonHoldMilliseconds;
        }
    }
}
