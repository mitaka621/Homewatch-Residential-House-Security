using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class EnvironmentTelemetryRepository : IEnvironmentTelemetryRepository, IDeviceTelemetryRepository
    {
        private const int _deletionBatchSize = 10000;

        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.EnvironmentSensor;

        public EnvironmentTelemetryRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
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
                    LatestTelemetryTime = db.EnvironmentTelemetry.Where(t => t.DeviceId == x.Id).Max(t => (DateTime?)t.LoggedTimeUTC)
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
                batchCount = await db.EnvironmentTelemetry
                    .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC < cutoffUtc)
                    .OrderBy(x => x.LoggedTimeUTC)
                    .Take(_deletionBatchSize)
                    .ExecuteDeleteAsync();

                deletedCount += batchCount;
            }
            while (batchCount == _deletionBatchSize);

            return deletedCount;
        }

        public async Task<bool> SaveTelemetryAsync(EnvironmentSensorPayloadDto payload)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.EnvironmentTelemetry.Add(_mapper.Map<EnvironmentTelemetry>(payload));

            return await dbContext.SaveChangesAsync() == 1;
        }

        public async Task<List<EnvironmentSensorPayloadDto>> GetLatestTelemetryAsync(Guid deviceId, int count)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var latestTelemetry = await dbContext.EnvironmentTelemetry
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId)
                .OrderByDescending(x => x.LoggedTimeUTC)
                .Take(count)
                .ToListAsync();

            return _mapper.Map<List<EnvironmentSensorPayloadDto>>(latestTelemetry);
        }

        public async IAsyncEnumerable<EnvironmentSensorPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var history = dbContext.EnvironmentTelemetry
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId && x.LoggedTimeUTC >= startUtc && x.LoggedTimeUTC <= endUtc)
                .OrderBy(x => x.LoggedTimeUTC)
                .Select(x => new EnvironmentSensorPayloadDto
                {
                    LoggedTimeUTC = x.LoggedTimeUTC,
                    CarbonDioxidePartsPerMillion = x.CarbonDioxidePartsPerMillion,
                    TemperatureCelsius = x.TemperatureCelsius,
                    HumidityPercent = x.HumidityPercent,
                    ParticleMassPm1 = x.ParticleMassPm1,
                    ParticleMassPm2p5 = x.ParticleMassPm2p5,
                    ParticleMassPm4 = x.ParticleMassPm4,
                    ParticleMassPm10 = x.ParticleMassPm10,
                    ParticleCountPm0p5 = x.ParticleCountPm0p5,
                    ParticleCountPm1 = x.ParticleCountPm1,
                    ParticleCountPm2p5 = x.ParticleCountPm2p5,
                    ParticleCountPm4 = x.ParticleCountPm4,
                    ParticleCountPm10 = x.ParticleCountPm10,
                    TypicalParticleSizeMicrometers = x.TypicalParticleSizeMicrometers,
                    VolatileOrganicCompoundIndex = x.VolatileOrganicCompoundIndex,
                    NitrogenOxideIndex = x.NitrogenOxideIndex
                })
                .AsAsyncEnumerable();

            await foreach (var telemetry in history)
            {
                yield return telemetry;
            }
        }
    }
}
