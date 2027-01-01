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

            await db.SmokeAlarmEvents
                .Where(x => (x.DeviceId == deviceId || x.DeviceId == null) && x.LoggedTimeUTC < cutoffUtc)
                .ExecuteDeleteAsync();

            return await db.SmokeAlarmTelemetry
                .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC < cutoffUtc)
                .ExecuteDeleteAsync();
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

        public async Task AddEventAsync(SmokeAlarmEventDto newEvent)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.SmokeAlarmEvents.Add(new SmokeAlarmEventRecord
            {
                DeviceId = newEvent.DeviceId,
                EventType = newEvent.EventType,
                LoggedTimeUTC = newEvent.LoggedTimeUTC,
                SoundedAlarmCount = newEvent.SoundedAlarmCount,
                TestedAlarmCount = newEvent.TestedAlarmCount
            });

            await dbContext.SaveChangesAsync();
        }

        public async Task<List<SmokeAlarmEventDto>> GetEventsAsync(int skip, int count)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.SmokeAlarmEvents
                .AsNoTracking()
                .Where(x => x.Device == null || x.Device.PairStatus == DevicePairStatus.Paired)
                .OrderByDescending(x => x.LoggedTimeUTC)
                .ThenBy(x => x.Id)
                .Skip(skip)
                .Take(count)
                .Select(x => new SmokeAlarmEventDto
                {
                    Id = x.Id,
                    DeviceId = x.DeviceId,
                    DeviceName = x.Device != null ? x.Device.Name ?? string.Empty : string.Empty,
                    LoggedTimeUTC = x.LoggedTimeUTC,
                    EventType = x.EventType,
                    SoundedAlarmCount = x.SoundedAlarmCount,
                    TestedAlarmCount = x.TestedAlarmCount
                })
                .ToListAsync();
        }

        public async Task<int> GetEventCountAsync()
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.SmokeAlarmEvents.CountAsync(x => x.Device == null || x.Device.PairStatus == DevicePairStatus.Paired);
        }

        public async Task<DateTime?> GetLatestEventTimeAsync(Guid deviceId, SmokeAlarmEventType eventType)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.SmokeAlarmEvents
                .Where(x => x.DeviceId == deviceId && x.EventType == eventType)
                .MaxAsync(x => (DateTime?)x.LoggedTimeUTC);
        }
    }
}
