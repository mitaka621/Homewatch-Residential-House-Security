using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.UnitOfWork;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class WaterLeakDetectorConfigurationRepository : IWaterLeakDetectorConfigurationRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public WaterLeakDetectorConfigurationRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task AddDefaultWaterLeakConfigurationToDeviceAsync(Guid deviceId, IUnitOfWork? uow = null)
        {
            if (uow != null)
            {
                var ownedDb = (HomewatchDBContext)uow.Db;

                ownedDb.WaterLeakDetectorConfigurations.Add(new() { DeviceId = deviceId });

                return;
            }

            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.WaterLeakDetectorConfigurations.Add(new() { DeviceId = deviceId });
            await dbContext.SaveChangesAsync();
        }

        public async Task<bool> UpdateConfigurationAsync(Guid deviceId, WaterLeakConfigurationDto configuration)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.WaterLeakDetectorConfigurations
                .Where(x => x.DeviceId == deviceId)
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.MinBatterySOCForAlert, configuration.MinimumBatteryStateOfChargeForAlert)
                .SetProperty(y => y.ChargeSenseVoltageThreashold, configuration.ChargeSenseVoltageThreshold)
                .SetProperty(y => y.MaxVoltageOverchargeWarning, configuration.MaximumVoltageOverchargeWarning));

            return result > 0;
        }

        public async Task<WaterLeakConfigurationDto?> GetWaterLeakConfigurationAsync(Guid deviceId)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var configuration = await dbContext.WaterLeakDetectorConfigurations
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId)
                .Select(x => new WaterLeakConfigurationDto()
                {
                    DeviceId = x.DeviceId,
                    DeviceName = x.Device.Name ?? string.Empty,
                    MinimumBatteryStateOfChargeForAlert = x.MinBatterySOCForAlert,
                    ChargeSenseVoltageThreshold = x.ChargeSenseVoltageThreashold,
                    MaximumVoltageOverchargeWarning = x.MaxVoltageOverchargeWarning,
                })
                .FirstOrDefaultAsync();

            return configuration;
        }
    }
}
