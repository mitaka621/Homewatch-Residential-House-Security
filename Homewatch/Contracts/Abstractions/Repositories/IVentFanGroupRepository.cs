using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IVentFanGroupRepository
    {
        Task<List<VentFanGroupDto>> GetGroupsAsync();

        Task<VentFanGroupDto?> GetGroupByFanAsync(Guid fanId);

        Task<Guid> CreateGroupAsync(string name);

        Task<bool> UpdateGroupAsync(VentFanGroupModel model);

        Task<bool> DeleteGroupAsync(Guid groupId);

        Task<bool> SetVentilatingAsync(Guid groupId, bool isVentilating);

        Task<bool> MoveFanAsync(Guid fanId, Guid? groupId);

        Task<bool> SwapFansAsync(Guid fanId, Guid otherFanId);

        Task<bool> IsPairedVentFanAsync(Guid deviceId);

        Task<bool> IsMasterFanAsync(Guid fanId);
    }
}
