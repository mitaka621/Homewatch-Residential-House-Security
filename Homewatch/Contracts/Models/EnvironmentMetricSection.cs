using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public class EnvironmentMetricSection
    {
        public required string Title { get; init; }

        public required string Icon { get; init; }

        public required string Description { get; init; }

        //null when the section does not show a table with the value ranges
        public string? RangeSource { get; init; }

        //null when either sensor can provide the values
        public EnvironmentSensorModule? RequiredSensor { get; init; }

        public EnvironmentSensorSettingGroup SensorSettings { get; init; }

        public required IReadOnlyList<EnvironmentMetric> Metrics { get; init; }
    }
}
