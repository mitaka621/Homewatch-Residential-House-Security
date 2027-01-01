using SmokeAlarmMockClient.Enums;

namespace SmokeAlarmMockClient.Simulation;

public class AlarmListener
{
    private const int _minimumFireBeeps = 3;

    private readonly TimeSpan _listeningDuration = TimeSpan.FromSeconds(5);
    private readonly TimeSpan _sampleInterval = TimeSpan.FromMilliseconds(10);
    private readonly SmokeAlarmSimulator _smokeAlarm;

    public AlarmListener(SmokeAlarmSimulator smokeAlarm)
    {
        _smokeAlarm = smokeAlarm;
    }

    public async Task<int> CountBeepsAsync(CancellationToken cancellationToken)
    {
        var endsAt = Environment.TickCount64 + (long)_listeningDuration.TotalMilliseconds;
        var beepCount = 0;
        var wasBeeping = false;

        while (Environment.TickCount64 < endsAt)
        {
            var isBeeping = _smokeAlarm.IsBeeping;

            if (isBeeping && !wasBeeping)
            {
                beepCount++;
            }

            wasBeeping = isBeeping;

            await Task.Delay(_sampleInterval, cancellationToken);
        }

        return beepCount;
    }

    public DetectorEvent Classify(int beepCount)
    {
        return beepCount switch
        {
            0 => DetectorEvent.None,
            >= _minimumFireBeeps => DetectorEvent.FireAlarm,
            _ => DetectorEvent.AlarmLowBatteryChirp
        };
    }
}
