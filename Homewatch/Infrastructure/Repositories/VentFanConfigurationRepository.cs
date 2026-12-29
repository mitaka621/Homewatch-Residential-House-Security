using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class VentFanConfigurationRepository : IVentFanConfigurationRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public VentFanConfigurationRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task<VentFanType> GetFanTypeAsync(Guid deviceId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.VentFanConfigurations
                .Where(x => x.DeviceId == deviceId)
                .Select(x => x.FanType)
                .FirstOrDefaultAsync();
        }

        public async Task SetFanTypeAsync(Guid deviceId, VentFanType fanType)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.VentFanConfigurations
                .Where(x => x.DeviceId == deviceId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.FanType, fanType));

            if (result == 0)
            {
                dbContext.VentFanConfigurations.Add(new VentFanConfiguration { DeviceId = deviceId, FanType = fanType });
                await dbContext.SaveChangesAsync();
            }
        }
    }
}
