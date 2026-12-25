namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IAlarmService
    {
        event Action? AlarmStopped;

        event Action<Guid>? NewDeviceRaisedTheAlarm;

        bool IsAlarmActive { get; }

        bool DidDeviceRaiseTheAlarm(Guid deviceId);

        void Trigger(Guid deviceId);

        void ResetAll();

        void RemoveDevice(Guid deviceId);

        void SendCurrentState(Guid deviceId);
    }
}
