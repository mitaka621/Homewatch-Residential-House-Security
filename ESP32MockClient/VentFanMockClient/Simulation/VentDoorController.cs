using System.Diagnostics;
using VentFanMockClient.Enums;
using VentFanMockClient.Services;

namespace VentFanMockClient.Simulation;

public class VentDoorController
{
    private readonly TimeSpan _closingFailsafeDuration = TimeSpan.FromSeconds(25);
    private readonly TimeSpan _movementStep = TimeSpan.FromMilliseconds(50);
    private readonly VentDoorMechanism _mechanism;
    private readonly EventLog _eventLog;

    private volatile DoorState _state = DoorState.Unknown;
    private volatile bool _isPositionAbnormal;

    public VentDoorController(VentDoorMechanism mechanism, EventLog eventLog)
    {
        _mechanism = mechanism;
        _eventLog = eventLog;
    }

    public event Action? MovementStarting;

    public DoorState State => _state;

    public bool IsPositionAbnormal => _isPositionAbnormal;

    public bool IsLimitSwitchEngaged => _mechanism.IsLimitSwitchEngaged;

    public async Task<bool> CloseAsync(CancellationToken cancellationToken)
    {
        if (_state == DoorState.Closed)
        {
            return true;
        }

        AnnounceMovement(DoorState.Closing);

        if (await MoveAsync(_mechanism.MoveDown, _closingFailsafeDuration, () => IsLimitSwitchEngaged, cancellationToken))
        {
            _state = DoorState.Closed;
            _isPositionAbnormal = false;
            _eventLog.Add("The door is closed");

            return true;
        }

        _state = DoorState.Unknown;
        _isPositionAbnormal = true;
        _eventLog.Add("The door never reached the limit switch, its position is unknown");

        return false;
    }

    public async Task<bool> OpenAsync(CancellationToken cancellationToken)
    {
        if (_state == DoorState.Open)
        {
            return true;
        }

        if (_state == DoorState.Unknown && !await CloseAsync(cancellationToken))
        {
            return false;
        }

        AnnounceMovement(DoorState.Opening);

        await MoveAsync(_mechanism.MoveUp, _mechanism.OpeningDuration, () => false, cancellationToken);

        _isPositionAbnormal = IsLimitSwitchEngaged;

        if (_isPositionAbnormal)
        {
            _state = DoorState.Unknown;
            _eventLog.Add("The door still touches the limit switch after opening, its position is unknown");

            return false;
        }

        _state = DoorState.Open;
        _eventLog.Add("The door is open");

        return true;
    }

    private void AnnounceMovement(DoorState movement)
    {
        _state = movement;
        _eventLog.Add($"The door is {movement.ToString().ToLowerInvariant()}");

        MovementStarting?.Invoke();
    }

    private async Task<bool> MoveAsync(Action<TimeSpan> move, TimeSpan maximumDuration, Func<bool> hasArrived, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var movedDuration = TimeSpan.Zero;

        while (movedDuration < maximumDuration)
        {
            if (hasArrived())
            {
                return true;
            }

            await Task.Delay(_movementStep, cancellationToken);

            var elapsed = stopwatch.Elapsed;
            move(elapsed - movedDuration);
            movedDuration = elapsed;
        }

        return hasArrived();
    }
}
