using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IEnvironmentSensorManagerService
    {
        event Action<EnvironmentSensorPayloadDto>? OnNewTelemetryAdded;

        Task IngestAsync(EnvironmentSensorPayloadDto payload, EnvironmentSensorInformationDto information, EnvironmentSensorConfigurationDto config);

        Task<EnvironmentSensorPayloadDto?> GetLatestTelemetryAsync(Guid deviceId);

        IAsyncEnumerable<EnvironmentSensorPayloadDto> GetTelemetryHistoryAsync(Guid deviceId, DateTime startUtc, DateTime endUtc);

        EnvironmentSensorInformationDto? GetInformation(Guid deviceId);
    }
}
