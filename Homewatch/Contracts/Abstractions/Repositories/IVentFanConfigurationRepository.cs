using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IVentFanConfigurationRepository
    {
        Task<VentFanType> GetFanTypeAsync(Guid deviceId);

        Task SetFanTypeAsync(Guid deviceId, VentFanType fanType);
    }
}
