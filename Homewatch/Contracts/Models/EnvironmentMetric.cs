using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;

namespace Homewatch.Contracts.Models
{
    public class EnvironmentMetric
    {
        public required string Name { get; init; }

        public string Unit { get; init; } = string.Empty;

        public string Format { get; init; } = "0.0";

        public required Func<EnvironmentSensorPayloadDto, double?> GetValue { get; init; }

        //null when the metric has no notifications
        public EnvironmentMetricAlertSettings? AlertSettings { get; init; }

        //ordered by the start of the band, the first band has no lower limit
        public required IReadOnlyList<EnvironmentMetricBand> Bands { get; init; }

        public bool AffectsOverallStatus { get; init; }

        public EnvironmentMetricBand? GetBand(EnvironmentSensorPayloadDto? payload)
        {
            var value = payload == null ? null : GetValue(payload);

            return value == null ? null : Bands.LastOrDefault(x => value >= x.From) ?? Bands[0];
        }
    }
}
