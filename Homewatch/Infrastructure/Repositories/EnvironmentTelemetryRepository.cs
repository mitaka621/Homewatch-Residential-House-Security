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
    }
}
