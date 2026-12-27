using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IVentFanRepository
    {
        Task<List<DeviceDto>> GetAllVentFansWithTypeAsync(DeviceFilterModel filterModel);
    }
}
