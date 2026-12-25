using Homewatch.Contracts.Constants;
using MudBlazor;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Models
{
    public class EnvironmentSensorConfigurationModel : IValidatableObject
    {
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Device name must be between 1 and 100 characters.")]
        [Label("Device Name")]
        public string DeviceName { get; set; } = string.Empty;

        public Guid DeviceId { get; set; }

        [Range(-10, 50, ErrorMessage = "Minimum temperature must be between -10 and 50.")]
        [Label("Minimum temperature")]
        public double MinimumTemperatureCelsius { get; set; } = EnvironmentSensorConfigurationDefaults.MinimumTemperatureCelsius;

        [Range(-10, 50, ErrorMessage = "Maximum temperature must be between -10 and 50.")]
        [Label("Maximum temperature")]
        public double MaximumTemperatureCelsius { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumTemperatureCelsius;

        [Range(0, 100, ErrorMessage = "Minimum humidity must be between 0 and 100.")]
        [Label("Minimum humidity")]
        public double MinimumHumidityPercent { get; set; } = EnvironmentSensorConfigurationDefaults.MinimumHumidityPercent;

        [Range(0, 100, ErrorMessage = "Maximum humidity must be between 0 and 100.")]
        [Label("Maximum humidity")]
        public double MaximumHumidityPercent { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumHumidityPercent;

        [Range(400, 5000, ErrorMessage = "Maximum carbon dioxide must be between 400 and 5000.")]
        [Label("Maximum carbon dioxide")]
        public double MaximumCarbonDioxidePartsPerMillion { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumCarbonDioxidePartsPerMillion;

        [Range(1, 1000, ErrorMessage = "Maximum PM2.5 must be between 1 and 1000.")]
        [Label("Maximum PM2.5")]
        public double MaximumParticleMassPm2p5 { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumParticleMassPm2p5;

        [Range(1, 1000, ErrorMessage = "Maximum PM10 must be between 1 and 1000.")]
        [Label("Maximum PM10")]
        public double MaximumParticleMassPm10 { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumParticleMassPm10;

        [Range(1, 500, ErrorMessage = "Maximum VOC index must be between 1 and 500.")]
        [Label("Maximum VOC index")]
        public double MaximumVolatileOrganicCompoundIndex { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumVolatileOrganicCompoundIndex;

        [Range(1, 500, ErrorMessage = "Maximum NOx index must be between 1 and 500.")]
        [Label("Maximum NOx index")]
        public double MaximumNitrogenOxideIndex { get; set; } = EnvironmentSensorConfigurationDefaults.MaximumNitrogenOxideIndex;

        [Range(0, 30, ErrorMessage = "Automatic fan cleaning interval must be between 0 and 30.")]
        [Label("Automatic fan cleaning interval")]
        public int FanCleaningIntervalDays { get; set; } = EnvironmentSensorConfigurationDefaults.FanCleaningIntervalDays;

        [Range(-10, 10, ErrorMessage = "Temperature correction must be between -10 and 10.")]
        [Label("Temperature correction")]
        public double TemperatureOffsetCelsius { get; set; } = EnvironmentSensorConfigurationDefaults.TemperatureOffsetCelsius;

        [Range(0, 3000, ErrorMessage = "Altitude must be between 0 and 3000.")]
        [Label("Altitude")]
        public int AltitudeMeters { get; set; } = EnvironmentSensorConfigurationDefaults.AltitudeMeters;

        public bool IsAutomaticSelfCalibrationEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.IsAutomaticSelfCalibrationEnabled;

        public bool AreTemperatureAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreTemperatureAlertsEnabled;

        public bool AreHumidityAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreHumidityAlertsEnabled;

        public bool AreCarbonDioxideAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreCarbonDioxideAlertsEnabled;

        public bool AreParticleMassPm2p5AlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreParticleMassPm2p5AlertsEnabled;

        public bool AreParticleMassPm10AlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreParticleMassPm10AlertsEnabled;

        public bool AreVolatileOrganicCompoundAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreVolatileOrganicCompoundAlertsEnabled;

        public bool AreNitrogenOxideAlertsEnabled { get; set; } = EnvironmentSensorConfigurationDefaults.AreNitrogenOxideAlertsEnabled;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (MinimumTemperatureCelsius >= MaximumTemperatureCelsius)
            {
                yield return new ValidationResult("Minimum temperature must be lower than the maximum temperature.");
            }

            if (MinimumHumidityPercent >= MaximumHumidityPercent)
            {
                yield return new ValidationResult("Minimum humidity must be lower than the maximum humidity.");
            }
        }
    }
}
