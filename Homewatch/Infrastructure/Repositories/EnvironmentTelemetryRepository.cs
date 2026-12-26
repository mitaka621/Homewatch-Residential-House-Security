using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class EnvironmentTelemetryRepository : IEnvironmentTelemetryRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public EnvironmentTelemetryRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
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
