using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IDeviceCategorySettingsRepository
    {
        Task<List<DeviceCategorySettingsDto>> GetAllAsync();

        Task UpdateCommunicationSettingsAsync(DeviceTypeCategories category, CommunicationPeriod expectedCommunicationPeriod, MissedCommunicationAction missedCommunicationAction);

        Task UpdateTelemetryRetentionAsync(DeviceTypeCategories category, RetentionPeriod telemetryRetention);

        Task<string?> ReplacePreviewVideoAsync(DeviceTypeCategories category, string previewVideoName, DateTime updatedAt);
    }
}
