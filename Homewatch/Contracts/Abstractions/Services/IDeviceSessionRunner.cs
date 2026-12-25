using Homewatch.Contracts.Dtos.DeviceDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IDeviceSessionRunner
    {
        Task RunAsync(IDeviceSessionHandler handler, ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, CancellationToken cancellationToken);
    }
}
