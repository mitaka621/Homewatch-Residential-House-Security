namespace Homewatch.Contracts.Enums
{
    //ordered from best to worst, the overall air status is the highest value of all metrics
    public enum EnvironmentSeverity
    {
        Neutral,
        Good,
        Moderate,
        Poor,
        Bad
    }
}
