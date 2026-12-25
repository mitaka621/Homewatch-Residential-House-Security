using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    //a band covers the values from its start up to the start of the next band
    public record EnvironmentMetricBand(double From, string Word, string Meaning, EnvironmentSeverity Severity);
}
