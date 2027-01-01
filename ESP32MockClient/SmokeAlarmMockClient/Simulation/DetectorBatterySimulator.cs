namespace SmokeAlarmMockClient.Simulation;

public class DetectorBatterySimulator
{
    private const decimal _minimumVolts = 3.5m;
    private const decimal _maximumVolts = 4.5m;
    private const decimal _chargerVolts = 5;
    private const decimal _backFeedVolts = 3;

    private readonly (decimal Volts, decimal Percent)[] _chargeCurve =
    [
        (4.20m, 100), (4.15m, 93), (4.10m, 86), (4.05m, 80), (4.00m, 73), (3.95m, 66), (3.90m, 57),
        (3.85m, 46), (3.80m, 35), (3.78m, 26), (3.75m, 16), (3.72m, 8), (3.65m, 0)
    ];

    private readonly Lock _lock = new();

    private decimal _volts = 4.05m;
    private bool _isChargerConnected;

    public decimal Volts
    {
        get
        {
            lock (_lock)
            {
                return _volts;
            }
        }
    }

    public decimal Percent => ConvertToPercent(Volts);

    public bool IsChargerConnected
    {
        get
        {
            lock (_lock)
            {
                return _isChargerConnected;
            }
        }
        set
        {
            lock (_lock)
            {
                _isChargerConnected = value;
            }
        }
    }

    public decimal ChargeSenseVolts => IsChargerConnected ? _chargerVolts : _backFeedVolts;

    public void Change(decimal volts)
    {
        lock (_lock)
        {
            _volts = Math.Clamp(_volts + volts, _minimumVolts, _maximumVolts);
        }
    }

    private decimal ConvertToPercent(decimal volts)
    {
        if (volts >= _chargeCurve[0].Volts)
        {
            return _chargeCurve[0].Percent;
        }

        for (var index = 1; index < _chargeCurve.Length; index++)
        {
            var low = _chargeCurve[index];

            if (volts >= low.Volts)
            {
                var high = _chargeCurve[index - 1];

                return low.Percent + (volts - low.Volts) / (high.Volts - low.Volts) * (high.Percent - low.Percent);
            }
        }

        return 0;
    }
}
