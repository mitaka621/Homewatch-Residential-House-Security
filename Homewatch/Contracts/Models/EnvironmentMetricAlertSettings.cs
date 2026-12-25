namespace Homewatch.Contracts.Models
{
    public class EnvironmentMetricAlertSettings
    {
        public required Func<EnvironmentSensorConfigurationModel, bool> GetIsEnabled { get; init; }

        public required Action<EnvironmentSensorConfigurationModel, bool> SetIsEnabled { get; init; }

        public Func<EnvironmentSensorConfigurationModel, double>? GetMinimum { get; init; }

        public Action<EnvironmentSensorConfigurationModel, double>? SetMinimum { get; init; }

        public required Func<EnvironmentSensorConfigurationModel, double> GetMaximum { get; init; }

        public required Action<EnvironmentSensorConfigurationModel, double> SetMaximum { get; init; }

        public double Step { get; init; } = 1;
    }
}
