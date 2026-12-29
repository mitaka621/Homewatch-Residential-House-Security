using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IVentFanGroupService
    {
        event Action? OnGroupsChanged;

        Task<List<VentFanGroupDto>> GetGroupsAsync();

        Task<Guid?> CreateGroupAsync(string name);

        Task<bool> UpdateGroupAsync(VentFanGroupModel model);

        Task<bool> DeleteGroupAsync(Guid groupId);

        Task<bool> MoveFanAsync(Guid fanId, Guid? groupId);

        Task<bool> SwapFansAsync(Guid fanId, Guid otherFanId);

        Task<bool> RetryAsync(Guid fanId);
    }
}
