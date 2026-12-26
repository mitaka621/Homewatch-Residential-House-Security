using Homewatch.Contracts.Dtos.TelemetryDtos;

namespace Homewatch.Contracts.Models
{
    public class CameraTelemetryMetric
    {
        public required string Name { get; init; }

        public string Unit { get; init; } = string.Empty;

        public int DecimalPlaces { get; init; }

        public required Func<CameraTelemetrySampleDto, string> GetRealtimeText { get; init; }

        //null when the metric has no average
        public Func<CameraTelemetryAveragesDto, string>? GetAverageText { get; init; }

        //null when the metric has no chart
        public Func<CameraTelemetrySampleDto, double>? GetChartValue { get; init; }
    }
}
