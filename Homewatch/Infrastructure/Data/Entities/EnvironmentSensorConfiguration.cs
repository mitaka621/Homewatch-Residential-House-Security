using Homewatch.Contracts.Constants;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    public class EnvironmentSensorConfiguration
    {
        [Key]
        public Guid DeviceId { get; set; }
        [ForeignKey(nameof(DeviceId))]
        public Device Device { get; set; } = null!;

        public double MinimumTemperatureCelsius { get; set; } = EnvironmentSensorConfigurationDefaults.MinimumTemperatureCelsius;

        public double MaximumTemperatureCelsius { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumTemperatureCelsius;

        public double MinimumHumidityPercent { get; set; } = EnvironmentSensorConfigurationDefaults.MinimumHumidityPercent;

        public double MaximumHumidityPercent { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumHumidityPercent;

        public double MaximumCarbonDioxidePartsPerMillion { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumCarbonDioxidePartsPerMillion;

        public double MaximumParticleMassPm2p5 { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumParticleMassPm2p5;

        public double MaximumParticleMassPm10 { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumParticleMassPm10;

        public double MaximumVolatileOrganicCompoundIndex { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumVolatileOrganicCompoundIndex;

        public double MaximumNitrogenOxideIndex { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumNitrogenOxideIndex;

        public int FanCleaningIntervalDays { get; set; } = EnvironmentSensorConfigurationDefaults.FanCleaningIntervalDays;

        public double TemperatureOffsetCelsius { get; set; } = EnvironmentSensorConfigurationDefaults.TemperatureOffsetCelsius;

        public int AltitudeMeters { get; set; } = EnvironmentSensorConfigurationDefaults.AltitudeMeters;

        public bool IsAutomaticSelfCalibrationEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.IsAutomaticSelfCalibrationEnabled;

        public bool AreTemperatureAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreTemperatureAlertsEnabled;

        public bool AreHumidityAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreHumidityAlertsEnabled;

        public bool AreCarbonDioxideAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreCarbonDioxideAlertsEnabled;

        public bool AreParticleMassPm2p5AlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreParticleMassPm2p5AlertsEnabled;

        public bool AreParticleMassPm10AlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreParticleMassPm10AlertsEnabled;

        public bool AreVolatileOrganicCompoundAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreVolatileOrganicCompoundAlertsEnabled;

        public bool AreNitrogenOxideAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreNitrogenOxideAlertsEnabled;
    }
}
