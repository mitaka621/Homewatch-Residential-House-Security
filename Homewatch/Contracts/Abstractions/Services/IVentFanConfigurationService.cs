using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IVentFanConfigurationService
    {
        Task<bool> UpdateConfigurationAsync(VentFanConfigurationModel model);

        Task<VentFanConfigurationModel> GetVentFanConfigurationAsync(Guid deviceId);
    }
}
