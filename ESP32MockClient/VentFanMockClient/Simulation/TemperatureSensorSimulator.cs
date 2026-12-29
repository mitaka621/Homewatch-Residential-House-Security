namespace VentFanMockClient.Simulation;

public class TemperatureSensorSimulator
{
    private const decimal _minimumCelsius = -55;
    private const decimal _maximumCelsius = 100;

    private readonly Lock _lock = new();

    private decimal _celsius = 24;
    private bool _isBroken;

    public bool IsBroken
    {
        get
        {
            lock (_lock)
            {
                return _isBroken;
            }
        }
        set
        {
            lock (_lock)
            {
                _isBroken = value;
            }
        }
    }

    public decimal ActualCelsius
    {
        get
        {
            lock (_lock)
            {
                return _celsius;
            }
        }
    }

    public decimal? MeasuredCelsius
    {
        get
        {
            lock (_lock)
            {
                return _isBroken ? null : _celsius;
            }
        }
    }

    public void Change(decimal degrees)
    {
        lock (_lock)
        {
            _celsius = Math.Clamp(_celsius + degrees, _minimumCelsius, _maximumCelsius);
        }
    }
}
