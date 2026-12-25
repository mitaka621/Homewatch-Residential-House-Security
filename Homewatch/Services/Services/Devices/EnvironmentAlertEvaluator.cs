using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Core.Services.Devices
{
    public class EnvironmentAlertEvaluator : IEnvironmentAlertEvaluator
    {
        private readonly TimeSpan _maximumReadingAge = TimeSpan.FromMinutes(15);

        public int RequiredConsecutiveReadings => 20;

        //an alert starts or ends only when several readings in a row agree, so a value hovering around the threshold does not cause repeated notifications
        public EnvironmentAlerts Evaluate(EnvironmentSensorPayloadDto current, IReadOnlyList<EnvironmentSensorPayloadDto> previousNewestFirst, EnvironmentSensorConfigurationDto config)
        {
            var activeAlerts = previousNewestFirst.Count > 0 ? previousNewestFirst[0].ActiveAlerts : EnvironmentAlerts.None;

            var enabledAlerts = Enum.GetValues<EnvironmentAlerts>()
                .Where(x => x != EnvironmentAlerts.None && IsAlertEnabled(x, config))
                .ToList();

            activeAlerts &= enabledAlerts.Aggregate(EnvironmentAlerts.None, (result, alert) => result | alert);

            var readings = previousNewestFirst
                .Where(x => current.LoggedTimeUTC - x.LoggedTimeUTC <= _maximumReadingAge)
                .Prepend(current)
                .Take(RequiredConsecutiveReadings)
                .ToList();

            if (readings.Count < RequiredConsecutiveReadings)
            {
                return activeAlerts;
            }

            foreach (var alert in enabledAlerts)
            {
                var states = readings.Select(x => IsThresholdExceeded(alert, x, config)).ToList();

                if (states.All(x => x == true))
                {
                    activeAlerts |= alert;
                }
                else if (states.All(x => x == false))
                {
                    activeAlerts &= ~alert;
                }
            }

            return activeAlerts;
        }

        public bool IsAlertEnabled(EnvironmentAlerts alert, EnvironmentSensorConfigurationDto config)
        {
            return alert switch
            {
                EnvironmentAlerts.TemperatureLow or EnvironmentAlerts.TemperatureHigh => config.AreTemperatureAlertsEnabled,
                EnvironmentAlerts.HumidityLow or EnvironmentAlerts.HumidityHigh => config.AreHumidityAlertsEnabled,
                EnvironmentAlerts.CarbonDioxideHigh => config.AreCarbonDioxideAlertsEnabled,
                EnvironmentAlerts.ParticleMassPm2p5High => config.AreParticleMassPm2p5AlertsEnabled,
                EnvironmentAlerts.ParticleMassPm10High => config.AreParticleMassPm10AlertsEnabled,
                EnvironmentAlerts.VolatileOrganicCompoundsHigh => config.AreVolatileOrganicCompoundAlertsEnabled,
                EnvironmentAlerts.NitrogenOxidesHigh => config.AreNitrogenOxideAlertsEnabled,
                _ => throw new ArgumentOutOfRangeException(nameof(alert), alert, null)
            };
        }

        private bool? IsThresholdExceeded(EnvironmentAlerts alert, EnvironmentSensorPayloadDto reading, EnvironmentSensorConfigurationDto config)
        {
            return alert switch
            {
                EnvironmentAlerts.TemperatureLow => IsBelow(reading.TemperatureCelsius, config.MinimumTemperatureCelsius),
                EnvironmentAlerts.TemperatureHigh => IsAbove(reading.TemperatureCelsius, config.MaximumTemperatureCelsius),
                EnvironmentAlerts.HumidityLow => IsBelow(reading.HumidityPercent, config.MinimumHumidityPercent),
                EnvironmentAlerts.HumidityHigh => IsAbove(reading.HumidityPercent, config.MaximumHumidityPercent),
                EnvironmentAlerts.CarbonDioxideHigh => IsAbove(reading.CarbonDioxidePartsPerMillion, config.MaximumCarbonDioxidePartsPerMillion),
                EnvironmentAlerts.ParticleMassPm2p5High => IsAbove(reading.ParticleMassPm2p5, config.MaximumParticleMassPm2p5),
                EnvironmentAlerts.ParticleMassPm10High => IsAbove(reading.ParticleMassPm10, config.MaximumParticleMassPm10),
                EnvironmentAlerts.VolatileOrganicCompoundsHigh => IsAbove(reading.VolatileOrganicCompoundIndex, config.MaximumVolatileOrganicCompoundIndex),
                EnvironmentAlerts.NitrogenOxidesHigh => IsAbove(reading.NitrogenOxideIndex, config.MaximumNitrogenOxideIndex),
                _ => throw new ArgumentOutOfRangeException(nameof(alert), alert, null)
            };
        }

        private bool? IsAbove(double? value, double threshold)
        {
            return value == null ? null : value > threshold;
        }

        private bool? IsBelow(double? value, double threshold)
        {
            return value == null ? null : value < threshold;
        }
    }
}
