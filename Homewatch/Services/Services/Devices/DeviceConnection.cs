using Homewatch.Contracts.Dtos.DeviceDtos;
using System.Threading.Channels;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceConnection
    {
        private const int _commandQueueCapacity = 32;

        private readonly CancellationTokenSource _disconnectRequest = new();
        private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly Channel<OutboundDeviceMessageDto> _commands = Channel.CreateBounded<OutboundDeviceMessageDto>(
            new BoundedChannelOptions(_commandQueueCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false,
            });

        public DeviceConnection(Guid deviceId, bool supportsAlarm, Task previousConnectionClosed)
        {
            DeviceId = deviceId;
            SupportsAlarm = supportsAlarm;
            PreviousConnectionClosed = previousConnectionClosed;
        }

        public Guid DeviceId { get; }

        public bool SupportsAlarm { get; }

        public Task PreviousConnectionClosed { get; }

        public Task Closed => _closed.Task;

        public CancellationToken DisconnectToken => _disconnectRequest.Token;

        public ChannelReader<OutboundDeviceMessageDto> Commands => _commands.Reader;

        public bool TryEnqueueCommand(OutboundDeviceMessageDto message)
        {
            return _commands.Writer.TryWrite(message);
        }

        public void CompleteCommands()
        {
            _commands.Writer.TryComplete();
        }

        public void Disconnect()
        {
            _disconnectRequest.Cancel();
        }

        public void MarkAsClosed()
        {
            _closed.TrySetResult();
        }
    }
}
