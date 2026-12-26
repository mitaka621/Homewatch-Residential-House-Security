using MudBlazor;

namespace Homewatch.Contracts.Models
{
    public class SmoothLineChartSeries
    {
        public required string Name { get; init; }

        public required List<SmoothLineChartPoint> Points { get; init; }

        //a longer pause between two points is shown as a break in the line
        public TimeSpan? MaximumGap { get; init; }

        public string Unit { get; init; } = string.Empty;

        public int DecimalPlaces { get; init; } = 1;

        public double? MaximumValue { get; init; }

        public Color Color { get; init; } = Color.Default;

        public bool IsDashed { get; init; }
    }
}
