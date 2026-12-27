using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IDeviceTelemetryRepository
    {
        DeviceTypeCategories DeviceCategory { get; }

        Task<Dictionary<Guid, DateTime>> GetLatestTelemetryTimesAsync();

        Task<int> DeleteTelemetryOlderThanAsync(Guid deviceId, DateTime cutoffUtc);
    }
}
