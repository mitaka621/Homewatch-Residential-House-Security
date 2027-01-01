using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class VentFanTelemetryRepository : IVentFanTelemetryRepository, IDeviceTelemetryRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.VentFan;

        public VentFanTelemetryRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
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
                    LatestTelemetryTime = db.VentFanTelemetry.Where(t => t.DeviceId == x.Id).Max(t => (DateTime?)t.LoggedTimeUTC)
                })
                .Where(x => x.LatestTelemetryTime != null)
                .ToDictionaryAsync(x => x.Id, x => x.LatestTelemetryTime!.Value);
        }

        public async Task<int> DeleteTelemetryOlderThanAsync(Guid deviceId, DateTime cutoffUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.VentFanTelemetry
                .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC < cutoffUtc)
                .ExecuteDeleteAsync();
        }

        public async Task<bool> SaveTelemetryAsync(VentFanPayloadDto payload)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.VentFanTelemetry.Add(_mapper.Map<VentFanTelemetry>(payload));

            return await dbContext.SaveChangesAsync() == 1;
        }

        public async Task<List<VentFanPayloadDto>> GetLatestTelemetryAsync(Guid deviceId, int count)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var latestTelemetry = await dbContext.VentFanTelemetry
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId)
                .OrderByDescending(x => x.LoggedTimeUTC)
                .Take(count)
                .ToListAsync();

            return _mapper.Map<List<VentFanPayloadDto>>(latestTelemetry);
        }

        public async Task<List<VentFanPayloadDto>> GetLatestTelemetryForDoorStateAsync(Guid deviceId, VentDoorState doorState, DateTime beforeUtc, int count)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var latestTelemetry = await dbContext.VentFanTelemetry
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC < beforeUtc)
                .Where(x => x.DoorState == doorState || x.IsDoorPositionAbnormal)
                .OrderByDescending(x => x.LoggedTimeUTC)
                .Take(count)
                .ToListAsync();

            return _mapper.Map<List<VentFanPayloadDto>>(latestTelemetry);
        }

        public async IAsyncEnumerable<VentFanPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var history = dbContext.VentFanTelemetry
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC >= startUtc && x.LoggedTimeUTC <= endUtc)
                .OrderBy(x => x.LoggedTimeUTC)
                .Select(x => new VentFanPayloadDto
                {
                    LoggedTimeUTC = x.LoggedTimeUTC,
                    FanRevolutionsPerMinute = x.FanRevolutionsPerMinute,
                    TemperatureCelsius = x.TemperatureCelsius
                })
                .AsAsyncEnumerable();

            await foreach (var telemetry in history)
            {
                yield return telemetry;
            }
        }
    }
}
