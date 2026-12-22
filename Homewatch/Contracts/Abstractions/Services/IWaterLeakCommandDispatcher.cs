using Homewatch.Contracts.Dtos.SecurityDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IWaterLeakCommandDispatcher
    {
        bool TryEnqueueConfig(Guid deviceId, params List<DeviceEspConfigDto> config);
    }
}
