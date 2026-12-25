using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IDeviceCommandDispatcher
    {
        bool TryEnqueueConfig(Guid deviceId, params List<DeviceEspConfigDto> config);

        bool TryEnqueueCommand(Guid deviceId, byte deviceSpecificCommand);

        bool TryEnqueueAcknowledgement(Guid deviceId);

        void EnqueueAlarmCommandForAllDevices(AlarmCommand command);
    }
}
