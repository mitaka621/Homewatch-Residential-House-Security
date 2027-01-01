using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public class DeviceCategorySettingsModel
    {
        public DeviceTypeCategories DeviceCategory { get; set; }

        public CommunicationPeriod ExpectedCommunicationPeriod { get; set; }

        public MissedCommunicationAction MissedCommunicationAction { get; set; }

        public RetentionPeriod TelemetryRetention { get; set; }

        public string? PreviewVideoName { get; set; }

        public DateTime? PreviewVideoUpdatedAt { get; set; }

        public bool IsTelemetrySaved { get; set; }

        public string? GetPreviewVideoUrl(IDeviceTypeVideoStorageService service)
        {
            return PreviewVideoName == null
                ? null
                : service.BuildPublicUrl(PreviewVideoName, PreviewVideoUpdatedAt.GetValueOrDefault());
        }
    }
}
