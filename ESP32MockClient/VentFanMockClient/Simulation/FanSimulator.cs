namespace VentFanMockClient.Simulation;

public class FanSimulator
{
    private const int _fullSpeed = 2850;
    private const double _speedGainPerSecond = 950;
    private const double _speedLossPerSecond = 570;
    private const int _measurementMilliseconds = 1000;
    private const int _measurementStep = 30;

    private readonly Lock _lock = new();

    private bool _isPowered;
    private bool _isJammed;
    private double _speed;
    private int _measuredSpeed;
    private long _poweredAt;
    private long _lastTurnedAt;
    private long _updatedAt = Environment.TickCount64;
    private long _measuredAt = Environment.TickCount64;

    public bool IsPowered
    {
        get
        {
            lock (_lock)
            {
                return _isPowered;
            }
        }
    }

    public bool IsJammed
    {
        get
        {
            lock (_lock)
            {
                return _isJammed;
            }
        }
        set
        {
            lock (_lock)
            {
                Advance();
                _isJammed = value;
            }
        }
    }

    public ushort RevolutionsPerMinute
    {
        get
        {
            lock (_lock)
            {
                Advance();

                return (ushort)_measuredSpeed;
            }
        }
    }

    public TimeSpan PoweredDuration
    {
        get
        {
            lock (_lock)
            {
                return _isPowered ? GetElapsedSince(_poweredAt) : TimeSpan.Zero;
            }
        }
    }

    public TimeSpan StandstillDuration
    {
        get
        {
            lock (_lock)
            {
                Advance();

                return GetElapsedSince(_lastTurnedAt);
            }
        }
    }

    public void SetPowered(bool isPowered)
    {
        lock (_lock)
        {
            Advance();

            if (isPowered && !_isPowered)
            {
                _poweredAt = Environment.TickCount64;
            }

            _isPowered = isPowered;
        }
    }

    private void Advance()
    {
        var now = Environment.TickCount64;
        var elapsedSeconds = (now - _updatedAt) / 1000.0;
        _updatedAt = now;

        _speed = CalculateSpeed(elapsedSeconds);

        if (_speed > 0)
        {
            _lastTurnedAt = now;
        }

        if (now - _measuredAt >= _measurementMilliseconds)
        {
            _measuredAt = now;
            _measuredSpeed = MeasureSpeed();
        }
    }

    private double CalculateSpeed(double elapsedSeconds)
    {
        if (_isJammed)
        {
            return 0;
        }

        return _isPowered
            ? Math.Min(_fullSpeed, _speed + _speedGainPerSecond * elapsedSeconds)
            : Math.Max(0, _speed - _speedLossPerSecond * elapsedSeconds);
    }

    private int MeasureSpeed()
    {
        if (_speed >= _fullSpeed)
        {
            return _fullSpeed + Random.Shared.Next(-1, 2) * _measurementStep;
        }

        return (int)(_speed / _measurementStep) * _measurementStep;
    }

    private TimeSpan GetElapsedSince(long timestamp)
    {
        return TimeSpan.FromMilliseconds(Environment.TickCount64 - timestamp);
    }
}
