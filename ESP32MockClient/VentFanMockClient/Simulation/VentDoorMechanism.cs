namespace VentFanMockClient.Simulation;

public class VentDoorMechanism
{
    private const double _closingSeconds = 16;

    private readonly Lock _lock = new();

    private double _openedPart;
    private bool _isJammed;

    public TimeSpan OpeningDuration { get; } = TimeSpan.FromSeconds(7);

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
                _isJammed = value;
            }
        }
    }

    public double OpenedPart
    {
        get
        {
            lock (_lock)
            {
                return _openedPart;
            }
        }
    }

    public bool IsLimitSwitchEngaged => OpenedPart <= 0;

    public void MoveUp(TimeSpan duration)
    {
        lock (_lock)
        {
            //a door that jams on its way up rests on the limit switch, otherwise the firmware would not notice the jam
            _openedPart = _isJammed ? 0 : Math.Min(1, _openedPart + duration / OpeningDuration);
        }
    }

    public void MoveDown(TimeSpan duration)
    {
        lock (_lock)
        {
            if (!_isJammed)
            {
                _openedPart = Math.Max(0, _openedPart - duration.TotalSeconds / _closingSeconds);
            }
        }
    }
}
