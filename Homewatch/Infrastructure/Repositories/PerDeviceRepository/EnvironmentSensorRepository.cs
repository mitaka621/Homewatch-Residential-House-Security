using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Infrastructure.Data;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories.PerDeviceRepository
{
    public class EnvironmentSensorRepository : DeviceRepository, IEnvironmentSensorRepository
    {
        public EnvironmentSensorRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper) : base(dbContextFactory, mapper) { }

        public async Task<List<EnvironmentSensorDto>> GetAllEnvironmentSensorsWithTypeAndLatestTelemetryAsync(DeviceFilterModel filterModel)
        {
            await using var db = await DbContextFactory.CreateDbContextAsync();

            var query = GetDeviceBaseFilterQuery(db, filterModel)
                .Where(x => x.DeviceType.DeviceCategory == DeviceTypeCategories.EnvironmentSensor)
                .Select(x => new EnvironmentSensorDto()
                {
                    Id = x.Id,
                    Fingerprint = x.Fingerprint,
                    PairStatus = x.PairStatus,
                    PublicKey = x.PublicKey,
                    CreatedAt = x.CreatedAt,
                    Ipv4Address = x.Ipv4Address,
                    Name = x.Name,
                    UpdatedAt = x.UpdatedAt,
                    DeviceType = Mapper.Map<DeviceTypeDto>(x.DeviceType),
                    LatestTelemetry = x.EnvironmentTelemetries!.OrderByDescending(t => t.LoggedTimeUTC).Select(t => new EnvironmentSensorPayloadDto()
                    {
                        TemperatureCelsius = t.TemperatureCelsius,
                        HumidityPercent = t.HumidityPercent,
                        CarbonDioxidePartsPerMillion = t.CarbonDioxidePartsPerMillion,
                        ParticleMassPm2p5 = t.ParticleMassPm2p5,
                        ActiveAlerts = t.ActiveAlerts,
                        LoggedTimeUTC = t.LoggedTimeUTC,
                    }).FirstOrDefault()
                });

            return await query.ToListAsync();
        }
    }
}
