using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.AutomationDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class AutomationRepository : IAutomationRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public AutomationRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
        }

        public async Task<DeviceAutomationDto?> GetAutomationAsync(Guid deviceId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var automation = await dbContext.Devices
                .AsNoTracking()
                .Where(x => x.Id == deviceId)
                .Select(x => new DeviceAutomationDto { IsEnabled = x.IsAutomationEnabled })
                .FirstOrDefaultAsync();

            if (automation == null)
            {
                return null;
            }

            var actions = await dbContext.AutomationActions
                .AsNoTracking()
                .Include(x => x.TargetDevice)
                .Where(x => x.DeviceId == deviceId)
                .OrderBy(x => x.Position)
                .ToListAsync();

            automation.Actions = _mapper.Map<List<AutomationActionDto>>(actions);

            return automation;
        }

        public async Task<bool> SetEnabledAsync(Guid deviceId, bool isEnabled)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.Devices
                .Where(x => x.Id == deviceId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsAutomationEnabled, isEnabled));

            return result > 0;
        }

        public async Task<bool> AddActionAsync(Guid deviceId, AutomationEvent automationEvent, Guid targetDeviceId, AutomationActionType actionType, int maximumActionCount)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var positions = await dbContext.AutomationActions
                .Where(x => x.DeviceId == deviceId && x.Event == automationEvent)
                .Select(x => x.Position)
                .ToListAsync();

            if (positions.Count >= maximumActionCount)
            {
                return false;
            }

            dbContext.AutomationActions.Add(new AutomationAction
            {
                DeviceId = deviceId,
                Event = automationEvent,
                Position = positions.Count == 0 ? 0 : positions.Max() + 1,
                ActionType = actionType,
                TargetDeviceId = targetDeviceId
            });

            return await dbContext.SaveChangesAsync() > 0;
        }

        public async Task<bool> RemoveActionAsync(Guid deviceId, Guid actionId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.AutomationActions
                .Where(x => x.Id == actionId && x.DeviceId == deviceId)
                .ExecuteDeleteAsync();

            return result > 0;
        }

        public async Task<bool> MoveActionAsync(Guid deviceId, Guid actionId, bool isUp)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var actions = await dbContext.AutomationActions
                .Where(x => x.DeviceId == deviceId)
                .OrderBy(x => x.Position)
                .ToListAsync();

            var action = actions.FirstOrDefault(x => x.Id == actionId);

            if (action == null)
            {
                return false;
            }

            var flow = actions.Where(x => x.Event == action.Event).ToList();
            var neighbour = flow.ElementAtOrDefault(flow.IndexOf(action) + (isUp ? -1 : 1));

            if (neighbour == null)
            {
                return false;
            }

            (action.Position, neighbour.Position) = (neighbour.Position, action.Position);

            return await dbContext.SaveChangesAsync() > 0;
        }
    }
}
