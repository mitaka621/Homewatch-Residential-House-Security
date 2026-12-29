using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IVentFanRepository
    {
        Task<List<VentFanDto>> GetAllVentFansWithTypeAndLatestTelemetryAsync(DeviceFilterModel filterModel);
    }
}
