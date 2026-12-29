using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Models;
using Homewatch.Core.Utilities;

namespace Homewatch.Core.Services.Devices
{
    public class VentFanGroupService : IVentFanGroupService
    {
        private const string _firstGroupName = "Room1";

        private readonly IVentFanGroupRepository _ventFanGroupRepository;
        private readonly IVentFanGroupControlService _ventFanGroupControlService;

        public event Action? OnGroupsChanged
        {
            add => _ventFanGroupControlService.OnGroupsChanged += value;
            remove => _ventFanGroupControlService.OnGroupsChanged -= value;
        }

        public VentFanGroupService(IVentFanGroupRepository ventFanGroupRepository, IVentFanGroupControlService ventFanGroupControlService)
        {
            _ventFanGroupRepository = ventFanGroupRepository;
            _ventFanGroupControlService = ventFanGroupControlService;
        }

        public async Task<List<VentFanGroupDto>> GetGroupsAsync()
        {
            var groups = await _ventFanGroupRepository.GetGroupsAsync();

            if (groups.Count > 0)
            {
                return groups;
            }

            await _ventFanGroupControlService.ChangeGroupsAsync(TryCreateFirstGroupAsync);

            return await _ventFanGroupRepository.GetGroupsAsync();
        }

        public async Task<Guid?> CreateGroupAsync(string name)
        {
            if (!MiscUtilities.ValidateModel(new VentFanGroupModel { Name = name }))
            {
                return null;
            }

            Guid? groupId = null;

            await _ventFanGroupControlService.ChangeGroupsAsync(async () =>
            {
                groupId = await _ventFanGroupRepository.CreateGroupAsync(name);

                return true;
            });

            return groupId;
        }

        public async Task<bool> UpdateGroupAsync(VentFanGroupModel model)
        {
            if (!MiscUtilities.ValidateModel(model))
            {
                return false;
            }

            return await _ventFanGroupControlService.ChangeGroupsAsync(() => _ventFanGroupRepository.UpdateGroupAsync(model));
        }

        public async Task<bool> DeleteGroupAsync(Guid groupId)
        {
            return await _ventFanGroupControlService.ChangeGroupsAsync(() => _ventFanGroupRepository.DeleteGroupAsync(groupId));
        }

        public async Task<bool> MoveFanAsync(Guid fanId, Guid? groupId)
        {
            return await _ventFanGroupControlService.ChangeGroupsAsync(() => _ventFanGroupRepository.MoveFanAsync(fanId, groupId));
        }

        public async Task<bool> SwapFansAsync(Guid fanId, Guid otherFanId)
        {
            return await _ventFanGroupControlService.ChangeGroupsAsync(() => _ventFanGroupRepository.SwapFansAsync(fanId, otherFanId));
        }

        public async Task<bool> RetryAsync(Guid fanId)
        {
            return await _ventFanGroupControlService.SyncRunningStateAsync(fanId);
        }

        private async Task<bool> TryCreateFirstGroupAsync()
        {
            if ((await _ventFanGroupRepository.GetGroupsAsync()).Count > 0)
            {
                return false;
            }

            await _ventFanGroupRepository.CreateGroupAsync(_firstGroupName);

            return true;
        }
    }
}
