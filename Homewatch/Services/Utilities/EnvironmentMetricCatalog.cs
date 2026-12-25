using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using MudBlazor;

namespace Homewatch.Core.Utilities
{
    public static class EnvironmentMetricCatalog
    {
        private static readonly IReadOnlyList<EnvironmentMetricBand> _temperatureBands =
        [
            new(double.NegativeInfinity, "Very cold", "Unhealthy for longer stays. Heat the room.", EnvironmentSeverity.Bad),
            new(12, "Cold", "Too cold for most people, especially children and older people.", EnvironmentSeverity.Poor),
            new(16, "Cool", "Fine for sleeping or activity, below the 18 °C recommended for living spaces.", EnvironmentSeverity.Moderate),
            new(18, "Comfortable", "The recommended range for living spaces.", EnvironmentSeverity.Good),
            new(25, "Warm", "Noticeably warm. Sleep and concentration may suffer.", EnvironmentSeverity.Moderate),
            new(28, "Hot", "Uncomfortable. Cool the room and drink enough water.", EnvironmentSeverity.Poor),
            new(32, "Very hot", "Risk of heat stress.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _humidityBands =
        [
            new(0, "Very dry", "Irritates the eyes, skin and airways. Causes static electricity.", EnvironmentSeverity.Poor),
            new(20, "Dry", "Slightly dry, common in winter with the heating on.", EnvironmentSeverity.Moderate),
            new(30, "Comfortable", "The recommended range for homes.", EnvironmentSeverity.Good),
            new(60, "Humid", "Mould and dust mites start to become a risk.", EnvironmentSeverity.Moderate),
            new(70, "Very humid", "Mould is likely if it stays this way. Ventilate or dehumidify.", EnvironmentSeverity.Poor),
            new(80, "Wet", "High risk of condensation and mould.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _carbonDioxideBands =
        [
            new(0, "Fresh", "Close to outdoor air, which is about 420 ppm.", EnvironmentSeverity.Good),
            new(800, "Acceptable", "Normal for an occupied room.", EnvironmentSeverity.Good),
            new(1000, "Stuffy", "The room needs more fresh air. Concentration may start to drop.", EnvironmentSeverity.Moderate),
            new(1500, "Poor", "Drowsiness and tiredness are likely. Open a window.", EnvironmentSeverity.Poor),
            new(2500, "Bad", "Headaches and poor concentration are likely. Ventilate now.", EnvironmentSeverity.Bad),
            new(5000, "Dangerous", "Above the common 8 hour workplace limit. Leave the room and ventilate.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _volatileOrganicCompoundBands =
        [
            new(0, "Warming up", "The sensor has just started and gives no index yet.", EnvironmentSeverity.Neutral),
            new(1, "Normal", "As clean as usual or cleaner. 100 is the average of the last 24 hours.", EnvironmentSeverity.Good),
            new(150, "Raised", "More gases than usual, for example from cooking or cleaning.", EnvironmentSeverity.Moderate),
            new(250, "High", "Clearly more gases than usual. Ventilate.", EnvironmentSeverity.Poor),
            new(400, "Very high", "A strong source is nearby. Remove it and ventilate now.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _nitrogenOxideBands =
        [
            new(0, "Warming up", "The sensor has just started and gives no index yet.", EnvironmentSeverity.Neutral),
            new(1, "Normal", "No nitrogen oxide event. 1 is the usual value.", EnvironmentSeverity.Good),
            new(20, "Raised", "Something is burning nearby, for example a gas stove or candle.", EnvironmentSeverity.Moderate),
            new(150, "High", "Strong combustion fumes. Ventilate.", EnvironmentSeverity.Poor),
            new(300, "Very high", "Very strong combustion fumes. Find the source and ventilate now.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _fineParticleBands =
        [
            new(0, "Clean", "Little or no health risk.", EnvironmentSeverity.Good),
            new(9, "Moderate", "Acceptable. Very sensitive people may notice it.", EnvironmentSeverity.Moderate),
            new(35.5, "Raised", "Unhealthy for children, older people and people with asthma.", EnvironmentSeverity.Poor),
            new(55.5, "Unhealthy", "Everyone may feel effects. Look for smoke and ventilate.", EnvironmentSeverity.Bad),
            new(125.5, "Very unhealthy", "Serious effects are possible. Avoid staying in the room.", EnvironmentSeverity.Bad),
            new(225.5, "Hazardous", "Emergency level. Leave the room.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _coarseParticleBands =
        [
            new(0, "Clean", "Little or no health risk.", EnvironmentSeverity.Good),
            new(55, "Moderate", "Acceptable. Very sensitive people may notice it.", EnvironmentSeverity.Moderate),
            new(155, "Raised", "Unhealthy for children, older people and people with asthma.", EnvironmentSeverity.Poor),
            new(255, "Unhealthy", "Everyone may feel effects. Look for the source of dust.", EnvironmentSeverity.Bad),
            new(355, "Very unhealthy", "Serious effects are possible. Avoid staying in the room.", EnvironmentSeverity.Bad),
            new(425, "Hazardous", "Emergency level. Leave the room.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _particleCountBands =
        [
            new(0, "Low", "Few particles, typical for clean indoor air.", EnvironmentSeverity.Good),
            new(60, "Moderate", "Usual while cooking or with outdoor pollution coming in.", EnvironmentSeverity.Moderate),
            new(250, "High", "Many particles. Look for smoke, cooking fumes or dust.", EnvironmentSeverity.Poor),
            new(400, "Very high", "Heavy smoke or dust.", EnvironmentSeverity.Bad),
        ];

        private static readonly IReadOnlyList<EnvironmentMetricBand> _particleSizeBands =
        [
            new(0, "Very fine", "Mostly smoke and combustion particles, which reach deep into the lungs.", EnvironmentSeverity.Neutral),
            new(0.5, "Fine", "Typical indoor mix of smoke, cooking fumes and haze.", EnvironmentSeverity.Neutral),
            new(1, "Mixed", "Fine particles together with household dust.", EnvironmentSeverity.Neutral),
            new(2.5, "Coarse", "Mostly dust, pollen or mould spores.", EnvironmentSeverity.Neutral),
        ];

        public static IReadOnlyList<EnvironmentMetricSection> Sections { get; } =
        [
            new()
            {
                Title = "Temperature",
                SensorSettings = EnvironmentSensorSettingGroup.Temperature,
                Icon = Icons.Material.Filled.Thermostat,
                Description = "How warm the air in the room is.",
                Metrics =
                [
                    new()
                    {
                        Name = "Temperature",
                        Unit = "°C",
                        GetValue = x => x.TemperatureCelsius,
                        Bands = _temperatureBands,
                        AffectsOverallStatus = true,
                        AlertSettings = new()
                        {
                            GetIsEnabled = x => x.AreTemperatureAlertsEnabled,
                            SetIsEnabled = (x, value) => x.AreTemperatureAlertsEnabled = value,
                            GetMinimum = x => x.MinimumTemperatureCelsius,
                            SetMinimum = (x, value) => x.MinimumTemperatureCelsius = value,
                            GetMaximum = x => x.MaximumTemperatureCelsius,
                            SetMaximum = (x, value) => x.MaximumTemperatureCelsius = value
                        }
                    }
                ]
            },
            new()
            {
                Title = "Humidity",
                Icon = Icons.Material.Filled.WaterDrop,
                Description = "How much moisture the air holds compared to the most it can hold at this temperature.",
                RangeSource = "Based on the common recommendation of 30 to 60 % for homes.",
                Metrics =
                [
                    new()
                    {
                        Name = "Relative humidity",
                        Unit = "%",
                        Format = "0",
                        GetValue = x => x.HumidityPercent,
                        Bands = _humidityBands,
                        AffectsOverallStatus = true,
                        AlertSettings = new()
                        {
                            GetIsEnabled = x => x.AreHumidityAlertsEnabled,
                            SetIsEnabled = (x, value) => x.AreHumidityAlertsEnabled = value,
                            GetMinimum = x => x.MinimumHumidityPercent,
                            SetMinimum = (x, value) => x.MinimumHumidityPercent = value,
                            GetMaximum = x => x.MaximumHumidityPercent,
                            SetMaximum = (x, value) => x.MaximumHumidityPercent = value
                        }
                    }
                ]
            },
            new()
            {
                Title = "Carbon dioxide",
                RequiredSensor = EnvironmentSensorModule.CarbonDioxide,
                SensorSettings = EnvironmentSensorSettingGroup.CarbonDioxide,
                Icon = Icons.Material.Filled.Co2,
                Description = "Rises when people breathe in a closed room, so it shows how well the room is ventilated.",
                RangeSource = "General ventilation guidance. 5000 ppm is the common 8 hour workplace limit.",
                Metrics =
                [
                    new()
                    {
                        Name = "Carbon dioxide",
                        Unit = "ppm",
                        Format = "0",
                        GetValue = x => x.CarbonDioxidePartsPerMillion,
                        Bands = _carbonDioxideBands,
                        AffectsOverallStatus = true,
                        AlertSettings = new()
                        {
                            GetIsEnabled = x => x.AreCarbonDioxideAlertsEnabled,
                            SetIsEnabled = (x, value) => x.AreCarbonDioxideAlertsEnabled = value,
                            GetMaximum = x => x.MaximumCarbonDioxidePartsPerMillion,
                            SetMaximum = (x, value) => x.MaximumCarbonDioxidePartsPerMillion = value,
                            Step = 100
                        }
                    }
                ]
            },
            new()
            {
                Title = "Volatile organic compounds",
                RequiredSensor = EnvironmentSensorModule.ParticleAndGas,
                Icon = Icons.Material.Filled.Science,
                Description = "Gases from cooking, cleaning products, paint, perfume and people. The index compares the air now with the last 24 hours, it is not a concentration.",
                RangeSource = "The index runs from 1 to 500. The words are a guide, not a health limit.",
                Metrics =
                [
                    new()
                    {
                        Name = "VOC index",
                        Format = "0",
                        GetValue = x => x.VolatileOrganicCompoundIndex,
                        Bands = _volatileOrganicCompoundBands,
                        AffectsOverallStatus = true,
                        AlertSettings = new()
                        {
                            GetIsEnabled = x => x.AreVolatileOrganicCompoundAlertsEnabled,
                            SetIsEnabled = (x, value) => x.AreVolatileOrganicCompoundAlertsEnabled = value,
                            GetMaximum = x => x.MaximumVolatileOrganicCompoundIndex,
                            SetMaximum = (x, value) => x.MaximumVolatileOrganicCompoundIndex = value,
                            Step = 10
                        }
                    }
                ]
            },
            new()
            {
                Title = "Nitrogen oxides",
                RequiredSensor = EnvironmentSensorModule.ParticleAndGas,
                Icon = Icons.Material.Filled.GasMeter,
                Description = "Gases from burning, such as gas stoves, candles and traffic. The index compares the air now with the last 24 hours, it is not a concentration.",
                RangeSource = "The index runs from 1 to 500. The words are a guide, not a health limit.",
                Metrics =
                [
                    new()
                    {
                        Name = "NOx index",
                        Format = "0",
                        GetValue = x => x.NitrogenOxideIndex,
                        Bands = _nitrogenOxideBands,
                        AffectsOverallStatus = true,
                        AlertSettings = new()
                        {
                            GetIsEnabled = x => x.AreNitrogenOxideAlertsEnabled,
                            SetIsEnabled = (x, value) => x.AreNitrogenOxideAlertsEnabled = value,
                            GetMaximum = x => x.MaximumNitrogenOxideIndex,
                            SetMaximum = (x, value) => x.MaximumNitrogenOxideIndex = value,
                            Step = 10
                        }
                    }
                ]
            },
            new()
            {
                Title = "Typical particle size",
                RequiredSensor = EnvironmentSensorModule.ParticleAndGas,
                Icon = Icons.Material.Filled.ZoomIn,
                Description = "The average size of the particles in the air. It hints at where they come from.",
                RangeSource = "There is no good or bad size, so this value does not affect the overall status.",
                Metrics =
                [
                    new() { Name = "Typical size", Unit = "µm", Format = "0.00", GetValue = x => x.TypicalParticleSizeMicrometers, Bands = _particleSizeBands }
                ]
            },
            new()
            {
                Title = "Particle mass",
                RequiredSensor = EnvironmentSensorModule.ParticleAndGas,
                Icon = Icons.Material.Filled.Grain,
                Description = "The weight of the particles in each cubic metre of air. PM2.5 means all particles up to 2.5 micrometres, so each value includes the smaller ones.",
                RangeSource = "PM2.5 and PM10 use the United States air quality index limits, which are meant for 24 hour averages. PM1 and PM4 have no limits of their own and are rated with the PM2.5 limits.",
                Metrics =
                [
                    new() { Name = "PM1", Unit = "µg/m³", GetValue = x => x.ParticleMassPm1, Bands = _fineParticleBands },
                    new()
                    {
                        Name = "PM2.5",
                        Unit = "µg/m³",
                        GetValue = x => x.ParticleMassPm2p5,
                        Bands = _fineParticleBands,
                        AffectsOverallStatus = true,
                        AlertSettings = new()
                        {
                            GetIsEnabled = x => x.AreParticleMassPm2p5AlertsEnabled,
                            SetIsEnabled = (x, value) => x.AreParticleMassPm2p5AlertsEnabled = value,
                            GetMaximum = x => x.MaximumParticleMassPm2p5,
                            SetMaximum = (x, value) => x.MaximumParticleMassPm2p5 = value
                        }
                    },
                    new() { Name = "PM4", Unit = "µg/m³", GetValue = x => x.ParticleMassPm4, Bands = _fineParticleBands },
                    new()
                    {
                        Name = "PM10",
                        Unit = "µg/m³",
                        GetValue = x => x.ParticleMassPm10,
                        Bands = _coarseParticleBands,
                        AffectsOverallStatus = true,
                        AlertSettings = new()
                        {
                            GetIsEnabled = x => x.AreParticleMassPm10AlertsEnabled,
                            SetIsEnabled = (x, value) => x.AreParticleMassPm10AlertsEnabled = value,
                            GetMaximum = x => x.MaximumParticleMassPm10,
                            SetMaximum = (x, value) => x.MaximumParticleMassPm10 = value
                        }
                    }
                ]
            },
            new()
            {
                Title = "Particle count",
                RequiredSensor = EnvironmentSensorModule.ParticleAndGas,
                Icon = Icons.Material.Filled.BlurOn,
                Description = "How many particles are in each cubic centimetre of air. Each value includes the smaller particles.",
                RangeSource = "No official limits exist. These ranges are estimated from the PM2.5 limits, so use the particle mass for decisions.",
                Metrics =
                [
                    new() { Name = "Up to 0.5 µm", Unit = "/cm³", Format = "0", GetValue = x => x.ParticleCountPm0p5, Bands = _particleCountBands },
                    new() { Name = "Up to 1 µm", Unit = "/cm³", Format = "0", GetValue = x => x.ParticleCountPm1, Bands = _particleCountBands },
                    new() { Name = "Up to 2.5 µm", Unit = "/cm³", Format = "0", GetValue = x => x.ParticleCountPm2p5, Bands = _particleCountBands },
                    new() { Name = "Up to 4 µm", Unit = "/cm³", Format = "0", GetValue = x => x.ParticleCountPm4, Bands = _particleCountBands },
                    new() { Name = "Up to 10 µm", Unit = "/cm³", Format = "0", GetValue = x => x.ParticleCountPm10, Bands = _particleCountBands }
                ]
            }
        ];
    }
}
