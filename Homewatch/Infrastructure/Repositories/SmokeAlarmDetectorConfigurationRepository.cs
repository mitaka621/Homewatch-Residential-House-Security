using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.UnitOfWork;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Infrastructure.Data;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class SmokeAlarmDetectorConfigurationRepository : ISmokeAlarmDetectorConfigurationRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public SmokeAlarmDetectorConfigurationRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
        }

        public async Task AddDefaultSmokeAlarmConfigurationToDeviceAsync(Guid deviceId, IUnitOfWork? uow = null)
        {
            if (uow != null)
            {
                var ownedDb = (HomewatchDBContext)uow.Db;

                ownedDb.SmokeAlarmDetectorConfigurations.Add(new() { DeviceId = deviceId });

                return;
            }

            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.SmokeAlarmDetectorConfigurations.Add(new() { DeviceId = deviceId });
            await dbContext.SaveChangesAsync();
        }

        public async Task<bool> UpdateConfigurationAsync(Guid deviceId, SmokeAlarmConfigurationDto configuration)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.SmokeAlarmDetectorConfigurations
                 .Where(x => x.DeviceId == deviceId)
                 .ExecuteUpdateAsync(x => x.SetProperty(y => y.MinBatterySOCForAlert, configuration.MinBatterySOCForAlert)
                 .SetProperty(y => y.ChargeSenseVoltageThreashold, configuration.ChargeSenseVoltageThreashold)
                 .SetProperty(y => y.MaxVoltageOverchargeWarning, configuration.MaxVoltageOverchargeWarning));

            return result > 0;
        }

        public async Task<SmokeAlarmConfigurationDto?> GetSmokeAlarmConfigurationAsync(Guid deviceId)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var configuration = await dbContext.SmokeAlarmDetectorConfigurations
                .AsNoTracking()
                .Select(x => new SmokeAlarmConfigurationDto()
                {
                    DeviceId = x.DeviceId,
                    ChargeSenseVoltageThreashold = x.ChargeSenseVoltageThreashold,
                    DeviceName = x.Device.Name ?? string.Empty,
                    MaxVoltageOverchargeWarning = x.MaxVoltageOverchargeWarning,
                    MinBatterySOCForAlert = x.MinBatterySOCForAlert,
                })
                .FirstOrDefaultAsync(c => c.DeviceId == deviceId);

            return configuration;
        }

        public async Task<int> CountDeviceConfigurationsAsync()
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.SmokeAlarmDetectorConfigurations.CountAsync();
        }

        public async Task<List<SmokeAlarmConfigurationDto>> GetAllConfigurationsAsync(params Guid[] deviceIds)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();
            var configurations = await dbContext.SmokeAlarmDetectorConfigurations
                .AsNoTracking()
                .Where(c => deviceIds.Contains(c.DeviceId))
                .ToListAsync();
            return _mapper.Map<List<SmokeAlarmConfigurationDto>>(configurations);
        }
    }
}
