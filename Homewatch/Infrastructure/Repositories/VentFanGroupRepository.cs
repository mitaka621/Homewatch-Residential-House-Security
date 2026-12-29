using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class VentFanGroupRepository : IVentFanGroupRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public VentFanGroupRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task<List<VentFanGroupDto>> GetGroupsAsync()
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var groups = await SelectGroups(dbContext, dbContext.VentFanGroups.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)).ToListAsync();

            foreach (var group in groups)
            {
                ApplyMaster(group);
            }

            return groups;
        }

        public async Task<VentFanGroupDto?> GetGroupByFanAsync(Guid fanId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var pairedMembers = GetPairedMembersQuery(dbContext);

            var group = await SelectGroups(dbContext, dbContext.VentFanGroups.Where(x => pairedMembers.Any(m => m.GroupId == x.Id && m.DeviceId == fanId)))
                .FirstOrDefaultAsync();

            if (group != null)
            {
                ApplyMaster(group);
            }

            return group;
        }

        public async Task<Guid> CreateGroupAsync(string name)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var group = new VentFanGroup { Name = name.Trim(), CreatedAt = DateTime.UtcNow };

            dbContext.VentFanGroups.Add(group);
            await dbContext.SaveChangesAsync();

            return group.Id;
        }

        public async Task<bool> UpdateGroupAsync(VentFanGroupModel model)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.VentFanGroups
                .Where(x => x.Id == model.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Name, model.Name.Trim())
                    .SetProperty(x => x.StartTemperatureCelsius, model.StartTemperatureCelsius)
                    .SetProperty(x => x.StopTemperatureCelsius, model.StopTemperatureCelsius));

            return result > 0;
        }

        public async Task<bool> DeleteGroupAsync(Guid groupId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.VentFanGroups
                .Where(x => x.Id == groupId)
                .ExecuteDeleteAsync();

            return result > 0;
        }

        public async Task<bool> SetVentilatingAsync(Guid groupId, bool isVentilating)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await SetVentilatingAsync(dbContext, groupId, isVentilating);
        }

        public async Task<bool> MoveFanAsync(Guid fanId, Guid? groupId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            if (!await IsPairedVentFanAsync(dbContext, fanId)
                || (groupId != null && !await dbContext.VentFanGroups.AnyAsync(x => x.Id == groupId)))
            {
                return false;
            }

            var previousGroupId = await dbContext.VentFanGroupMembers
                .Where(x => x.DeviceId == fanId)
                .Select(x => (Guid?)x.GroupId)
                .FirstOrDefaultAsync();

            if (previousGroupId == groupId)
            {
                return true;
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync();

            if (previousGroupId != null)
            {
                await dbContext.VentFanGroupMembers
                    .Where(x => x.DeviceId == fanId)
                    .ExecuteDeleteAsync();
            }

            if (groupId != null)
            {
                if (!await GetPairedMembersQuery(dbContext).AnyAsync(x => x.GroupId == groupId))
                {
                    await SetVentilatingAsync(dbContext, groupId.Value, false);
                }

                var lastPosition = await dbContext.VentFanGroupMembers
                    .Where(x => x.GroupId == groupId)
                    .MaxAsync(x => (int?)x.Position);

                dbContext.VentFanGroupMembers.Add(new VentFanGroupMember
                {
                    DeviceId = fanId,
                    GroupId = groupId.Value,
                    Position = lastPosition + 1 ?? 0
                });
                await dbContext.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            return true;
        }

        public async Task<bool> SwapFansAsync(Guid fanId, Guid otherFanId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var members = await GetPairedMembersQuery(dbContext)
                .AsTracking()
                .Where(x => x.DeviceId == fanId || x.DeviceId == otherFanId)
                .ToListAsync();

            if (members.Count != 2 || members[0].GroupId != members[1].GroupId)
            {
                return false;
            }

            (members[0].Position, members[1].Position) = (members[1].Position, members[0].Position);
            await dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> IsPairedVentFanAsync(Guid deviceId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await IsPairedVentFanAsync(dbContext, deviceId);
        }

        public async Task<bool> IsMasterFanAsync(Guid fanId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var pairedMembers = GetPairedMembersQuery(dbContext);

            return await pairedMembers
                .AnyAsync(x => x.DeviceId == fanId && !pairedMembers.Any(m => m.GroupId == x.GroupId && m.Position < x.Position));
        }

        private IQueryable<VentFanGroupDto> SelectGroups(HomewatchDBContext dbContext, IQueryable<VentFanGroup> groups)
        {
            var pairedMembers = GetPairedMembersQuery(dbContext);

            return groups
                .AsNoTracking()
                .Select(x => new VentFanGroupDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    StartTemperatureCelsius = x.StartTemperatureCelsius,
                    StopTemperatureCelsius = x.StopTemperatureCelsius,
                    IsVentilating = x.IsVentilating,
                    Fans = pairedMembers
                        .Where(m => m.GroupId == x.Id)
                        .OrderBy(m => m.Position)
                        .Select(m => new VentFanGroupMemberDto { DeviceId = m.DeviceId })
                        .ToList()
                });
        }

        private void ApplyMaster(VentFanGroupDto group)
        {
            if (group.Fans.Count == 0)
            {
                group.IsVentilating = false;
            }
            else
            {
                group.Fans[0].IsMaster = true;
            }
        }

        private IQueryable<VentFanGroupMember> GetPairedMembersQuery(HomewatchDBContext dbContext)
        {
            return dbContext.VentFanGroupMembers
                .AsNoTracking()
                .Where(x => x.Device.PairStatus == DevicePairStatus.Paired && x.Device.DeviceType.DeviceCategory == DeviceTypeCategories.VentFan);
        }

        private async Task<bool> IsPairedVentFanAsync(HomewatchDBContext dbContext, Guid deviceId)
        {
            return await dbContext.Devices
                .AnyAsync(x => x.Id == deviceId && x.PairStatus == DevicePairStatus.Paired && x.DeviceType.DeviceCategory == DeviceTypeCategories.VentFan);
        }

        private async Task<bool> SetVentilatingAsync(HomewatchDBContext dbContext, Guid groupId, bool isVentilating)
        {
            var result = await dbContext.VentFanGroups
                .Where(x => x.Id == groupId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsVentilating, isVentilating));

            return result > 0;
        }
    }
}
