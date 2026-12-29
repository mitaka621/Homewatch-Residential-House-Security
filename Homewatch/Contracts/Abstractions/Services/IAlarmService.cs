using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IAlarmService
    {
        event Action? AlarmStopped;

        event Action<Guid>? NewDeviceRaisedTheAlarm;

        bool IsAlarmActive { get; }

        bool DidDeviceRaiseTheAlarm(Guid deviceId);

        bool Trigger(Guid deviceId, AlarmTriggerSource source = AlarmTriggerSource.Device, string description = "");

        void ResetAll(string userName);

        void RemoveDevice(Guid deviceId, string userName);

        void SendCurrentState(Guid deviceId);
    }
}
