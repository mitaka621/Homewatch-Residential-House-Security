using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IEnvironmentTelemetryRepository
    {
        Task<bool> SaveTelemetryAsync(EnvironmentSensorPayloadDto payload);

        Task<List<EnvironmentSensorPayloadDto>> GetLatestTelemetryAsync(Guid deviceId, int count);

        IAsyncEnumerable<EnvironmentSensorPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);
    }
}
