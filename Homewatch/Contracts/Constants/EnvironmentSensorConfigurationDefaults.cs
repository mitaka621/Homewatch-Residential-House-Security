namespace Homewatch.Contracts.Constants
{
    public static class EnvironmentSensorConfigurationDefaults
    {
        public const double MinimumTemperatureCelsius = 0;

        public const double MaximumTemperatureCelsius = 35;

        public const double MinimumHumidityPercent = 25;

        public const double MaximumHumidityPercent = 70;

        public const double MaximumCarbonDioxidePartsPerMillion = 1500;

        public const double MaximumParticleMassPm2p5 = 35;

        public const double MaximumParticleMassPm10 = 150;

        public const double MaximumVolatileOrganicCompoundIndex = 250;

        public const double MaximumNitrogenOxideIndex = 150;

        public const int FanCleaningIntervalDays = 7;

        public const double TemperatureOffsetCelsius = 0;

        public const int AltitudeMeters = 0;

        public const bool IsAutomaticSelfCalibrationEnabled = true;

        public const bool AreTemperatureAlertsEnabled = true;

        public const bool AreHumidityAlertsEnabled = true;

        public const bool AreCarbonDioxideAlertsEnabled = true;

        public const bool AreParticleMassPm2p5AlertsEnabled = true;

        public const bool AreParticleMassPm10AlertsEnabled = true;

        public const bool AreVolatileOrganicCompoundAlertsEnabled = true;

        public const bool AreNitrogenOxideAlertsEnabled = true;
    }
}
