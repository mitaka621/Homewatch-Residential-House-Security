using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class WaterLeakTelemetryRepository : IWaterLeakTelemetryRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public WaterLeakTelemetryRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
        }

        public async Task<bool> SavePayloadAsync(WaterLeakDetectorPayloadDto waterLeakDetectorPayload)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.WaterLeakTelemetry.Add(_mapper.Map<WaterLeakTelemetry>(waterLeakDetectorPayload));

            return await dbContext.SaveChangesAsync() == 1;
        }

        public async Task<WaterLeakDetectorPayloadDto?> GetLatestTelemetryForDetectorAsync(Guid deviceId)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var latestTelemetry = await dbContext.WaterLeakTelemetry
                .AsNoTracking()
                .Where(t => t.DeviceId == deviceId)
                .OrderByDescending(t => t.LoggedTimeUTC)
                .FirstOrDefaultAsync();

            return latestTelemetry == null ? null : _mapper.Map<WaterLeakDetectorPayloadDto>(latestTelemetry);
        }

        public async Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.WaterLeakTelemetry
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC >= startUtc && x.LoggedTimeUTC <= endUtc)
                .OrderBy(x => x.LoggedTimeUTC)
                .Select(x => new BatteryReadingDto
                {
                    LoggedTimeUTC = x.LoggedTimeUTC,
                    StateOfChargePercent = x.BatteryStateOfChargePercent,
                    Voltage = x.BatteryVoltage
                })
                .ToListAsync();
        }
    }
}
