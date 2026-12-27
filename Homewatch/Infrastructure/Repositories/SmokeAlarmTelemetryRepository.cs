using MapsterMapper;
using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class SmokeAlarmTelemetryRepository : ISmokeAlarmTelemetryRepository, IDeviceTelemetryRepository
    {
        private const int _deletionBatchSize = 10000;

        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.SmokeAlarm;

        public SmokeAlarmTelemetryRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
        }

        public async Task<Dictionary<Guid, DateTime>> GetLatestTelemetryTimesAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.Devices
                .AsNoTracking()
                .Where(x => x.DeviceType.DeviceCategory == DeviceCategory)
                .Select(x => new
                {
                    x.Id,
                    LatestTelemetryTime = db.SmokeAlarmTelemetry.Where(t => t.DeviceId == x.Id).Max(t => (DateTime?)t.LoggedTimeUTC)
                })
                .Where(x => x.LatestTelemetryTime != null)
                .ToDictionaryAsync(x => x.Id, x => x.LatestTelemetryTime!.Value);
        }

        public async Task<int> DeleteTelemetryOlderThanAsync(Guid deviceId, DateTime cutoffUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var deletedCount = 0;
            int batchCount;

            do
            {
                batchCount = await db.SmokeAlarmTelemetry
                    .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC < cutoffUtc)
                    .OrderBy(x => x.LoggedTimeUTC)
                    .Take(_deletionBatchSize)
                    .ExecuteDeleteAsync();

                deletedCount += batchCount;
            }
            while (batchCount == _deletionBatchSize);

            return deletedCount;
        }

        public async Task<bool> SavePayloadAsync(SmokeAlarmDetectorPayloadDto smokeAlarmDetectorPayload)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.SmokeAlarmTelemetry.Add(_mapper.Map<SmokeAlarmTelemetry>(smokeAlarmDetectorPayload));

            return await dbContext.SaveChangesAsync() == 1;
        }

        public async Task<SmokeAlarmDetectorPayloadDto?> GetLatestTelemetryForDetectorAsync(Guid deviceId)
        {
            var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var latestTelemetry = await dbContext.SmokeAlarmTelemetry
                .AsNoTracking()
                .Where(t => t.DeviceId == deviceId)
                .OrderByDescending(t => t.LoggedTimeUTC)
                .Select(x => _mapper.Map<SmokeAlarmDetectorPayloadDto>(x))
                .FirstOrDefaultAsync();

            return latestTelemetry;
        }

        public async Task<List<BatteryReadingDto>> GetBatteryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.SmokeAlarmTelemetry
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC >= startUtc && x.LoggedTimeUTC <= endUtc)
                .OrderBy(x => x.LoggedTimeUTC)
                .Select(x => new BatteryReadingDto
                {
                    LoggedTimeUTC = x.LoggedTimeUTC,
                    StateOfChargePercent = x.BatterySOCPercent,
                    Voltage = x.BatteryVoltage
                })
                .ToListAsync();
        }
    }
}
