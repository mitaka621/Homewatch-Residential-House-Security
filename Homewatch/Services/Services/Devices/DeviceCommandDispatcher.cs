using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceCommandDispatcher : IDeviceCommandDispatcher
    {
        private readonly ActiveDeviceConnections _activeDeviceConnections;

        public DeviceCommandDispatcher(ActiveDeviceConnections activeDeviceConnections)
        {
            _activeDeviceConnections = activeDeviceConnections;
        }

        public bool TryEnqueueConfig(Guid deviceId, params List<DeviceEspConfigDto> config)
        {
            return TryEnqueue(deviceId, new OutboundDeviceMessageDto { Command = DeviceCommand.SaveNewConfig, Config = config });
        }

        public bool TryEnqueueCommand(Guid deviceId, byte deviceSpecificCommand)
        {
            return TryEnqueue(deviceId, CreateDeviceSpecificCommand(deviceSpecificCommand));
        }

        public bool TryEnqueueAcknowledgement(Guid deviceId)
        {
            return TryEnqueue(deviceId, new OutboundDeviceMessageDto { Command = DeviceCommand.PayloadAck });
        }

        public void EnqueueAlarmCommandForAllDevices(AlarmCommand command)
        {
            foreach (var connection in _activeDeviceConnections.GetAll().Where(connection => connection.SupportsAlarm))
            {
                connection.TryEnqueueCommand(CreateDeviceSpecificCommand((byte)command));
            }
        }

        private bool TryEnqueue(Guid deviceId, OutboundDeviceMessageDto message)
        {
            return _activeDeviceConnections.Find(deviceId)?.TryEnqueueCommand(message) ?? false;
        }

        private OutboundDeviceMessageDto CreateDeviceSpecificCommand(byte command)
        {
            return new OutboundDeviceMessageDto { Command = DeviceCommand.RunDeviceSpecificCommand, DeviceSpecificCommand = command };
        }
    }
}
