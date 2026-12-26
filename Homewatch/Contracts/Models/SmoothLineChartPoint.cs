namespace Homewatch.Contracts.Models
{
    public readonly record struct SmoothLineChartPoint(long UnixMilliseconds, double? Value);
}
