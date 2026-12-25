using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.UnitOfWork;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class EnvironmentSensorConfigurationRepository : IEnvironmentSensorConfigurationRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public EnvironmentSensorConfigurationRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task AddDefaultEnvironmentSensorConfigurationToDeviceAsync(Guid deviceId, IUnitOfWork? uow = null)
        {
            if (uow != null)
            {
                var ownedDb = (HomewatchDBContext)uow.Db;

                ownedDb.EnvironmentSensorConfigurations.Add(new() { DeviceId = deviceId });

                return;
            }

            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            dbContext.EnvironmentSensorConfigurations.Add(new() { DeviceId = deviceId });
            await dbContext.SaveChangesAsync();
        }

        public async Task<bool> UpdateConfigurationAsync(Guid deviceId, EnvironmentSensorConfigurationDto configuration)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var result = await dbContext.EnvironmentSensorConfigurations
                .Where(x => x.DeviceId == deviceId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.MinimumTemperatureCelsius, configuration.MinimumTemperatureCelsius)
                    .SetProperty(x => x.MaximumTemperatureCelsius, configuration.MaximumTemperatureCelsius)
                    .SetProperty(x => x.MinimumHumidityPercent, configuration.MinimumHumidityPercent)
                    .SetProperty(x => x.MaximumHumidityPercent, configuration.MaximumHumidityPercent)
                    .SetProperty(x => x.MaximumCarbonDioxidePartsPerMillion, configuration.MaximumCarbonDioxidePartsPerMillion)
                    .SetProperty(x => x.MaximumParticleMassPm2p5, configuration.MaximumParticleMassPm2p5)
                    .SetProperty(x => x.MaximumParticleMassPm10, configuration.MaximumParticleMassPm10)
                    .SetProperty(x => x.MaximumVolatileOrganicCompoundIndex, configuration.MaximumVolatileOrganicCompoundIndex)
                    .SetProperty(x => x.MaximumNitrogenOxideIndex, configuration.MaximumNitrogenOxideIndex)
                    .SetProperty(x => x.FanCleaningIntervalDays, configuration.FanCleaningIntervalDays)
                    .SetProperty(x => x.TemperatureOffsetCelsius, configuration.TemperatureOffsetCelsius)
                    .SetProperty(x => x.AltitudeMeters, configuration.AltitudeMeters)
                    .SetProperty(x => x.IsAutomaticSelfCalibrationEnabled, configuration.IsAutomaticSelfCalibrationEnabled)
                    .SetProperty(x => x.AreTemperatureAlertsEnabled, configuration.AreTemperatureAlertsEnabled)
                    .SetProperty(x => x.AreHumidityAlertsEnabled, configuration.AreHumidityAlertsEnabled)
                    .SetProperty(x => x.AreCarbonDioxideAlertsEnabled, configuration.AreCarbonDioxideAlertsEnabled)
                    .SetProperty(x => x.AreParticleMassPm2p5AlertsEnabled, configuration.AreParticleMassPm2p5AlertsEnabled)
                    .SetProperty(x => x.AreParticleMassPm10AlertsEnabled, configuration.AreParticleMassPm10AlertsEnabled)
                    .SetProperty(x => x.AreVolatileOrganicCompoundAlertsEnabled, configuration.AreVolatileOrganicCompoundAlertsEnabled)
                    .SetProperty(x => x.AreNitrogenOxideAlertsEnabled, configuration.AreNitrogenOxideAlertsEnabled));

            return result > 0;
        }

        public async Task<EnvironmentSensorConfigurationDto?> GetEnvironmentSensorConfigurationAsync(Guid deviceId)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.EnvironmentSensorConfigurations
                .AsNoTracking()
                .Where(x => x.DeviceId == deviceId)
                .Select(x => new EnvironmentSensorConfigurationDto()
                {
                    DeviceId = x.DeviceId,
                    DeviceName = x.Device.Name ?? string.Empty,
                    MinimumTemperatureCelsius = x.MinimumTemperatureCelsius,
                    MaximumTemperatureCelsius = x.MaximumTemperatureCelsius,
                    MinimumHumidityPercent = x.MinimumHumidityPercent,
                    MaximumHumidityPercent = x.MaximumHumidityPercent,
                    MaximumCarbonDioxidePartsPerMillion = x.MaximumCarbonDioxidePartsPerMillion,
                    MaximumParticleMassPm2p5 = x.MaximumParticleMassPm2p5,
                    MaximumParticleMassPm10 = x.MaximumParticleMassPm10,
                    MaximumVolatileOrganicCompoundIndex = x.MaximumVolatileOrganicCompoundIndex,
                    MaximumNitrogenOxideIndex = x.MaximumNitrogenOxideIndex,
                    FanCleaningIntervalDays = x.FanCleaningIntervalDays,
                    TemperatureOffsetCelsius = x.TemperatureOffsetCelsius,
                    AltitudeMeters = x.AltitudeMeters,
                    IsAutomaticSelfCalibrationEnabled = x.IsAutomaticSelfCalibrationEnabled,
                    AreTemperatureAlertsEnabled = x.AreTemperatureAlertsEnabled,
                    AreHumidityAlertsEnabled = x.AreHumidityAlertsEnabled,
                    AreCarbonDioxideAlertsEnabled = x.AreCarbonDioxideAlertsEnabled,
                    AreParticleMassPm2p5AlertsEnabled = x.AreParticleMassPm2p5AlertsEnabled,
                    AreParticleMassPm10AlertsEnabled = x.AreParticleMassPm10AlertsEnabled,
                    AreVolatileOrganicCompoundAlertsEnabled = x.AreVolatileOrganicCompoundAlertsEnabled,
                    AreNitrogenOxideAlertsEnabled = x.AreNitrogenOxideAlertsEnabled,
                })
                .FirstOrDefaultAsync();
        }
    }
}
