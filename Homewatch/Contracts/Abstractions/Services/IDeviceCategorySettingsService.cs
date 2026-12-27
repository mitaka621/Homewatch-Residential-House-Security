using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IDeviceCategorySettingsService
    {
        Task<List<DeviceCategorySettingsModel>> GetAllAsync();

        Task UpdateCommunicationSettingsAsync(DeviceTypeCategories category, CommunicationPeriod expectedCommunicationPeriod, MissedCommunicationAction missedCommunicationAction);

        Task UpdateTelemetryRetentionAsync(DeviceTypeCategories category, RetentionPeriod telemetryRetention);

        Task UpdatePreviewVideoAsync(DeviceTypeCategories category, IBrowserFile file, CancellationToken cancellationToken);
    }
}
