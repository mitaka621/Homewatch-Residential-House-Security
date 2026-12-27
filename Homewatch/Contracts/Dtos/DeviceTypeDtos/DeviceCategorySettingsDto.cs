using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.DeviceTypeDtos
{
    public class DeviceCategorySettingsDto
    {
        public DeviceTypeCategories DeviceCategory { get; set; }

        public CommunicationPeriod ExpectedCommunicationPeriod { get; set; } = DeviceCategorySettingsDefaults.ExpectedCommunicationPeriod;

        public MissedCommunicationAction MissedCommunicationAction { get; set; } = DeviceCategorySettingsDefaults.MissedCommunicationAction;

        public RetentionPeriod TelemetryRetention { get; set; } = DeviceCategorySettingsDefaults.TelemetryRetention;

        public string? PreviewVideoName { get; set; }

        public DateTime? PreviewVideoUpdatedAt { get; set; }
    }
}
