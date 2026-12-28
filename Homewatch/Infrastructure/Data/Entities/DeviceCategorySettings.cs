using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Infrastructure.Data.Entities
{
    public class DeviceCategorySettings
    {
        [Key]
        public DeviceTypeCategories DeviceCategory { get; set; }

        public CommunicationPeriod ExpectedCommunicationPeriod { get; set; } = DeviceCategorySettingsDefaults.ExpectedCommunicationPeriod;

        public MissedCommunicationAction MissedCommunicationAction { get; set; } = DeviceCategorySettingsDefaults.MissedCommunicationAction;

        public RetentionPeriod TelemetryRetention { get; set; } = DeviceCategorySettingsDefaults.TelemetryRetention;

        [MaxLength(500)]
        public string? PreviewVideoName { get; set; }

        public DateTime? PreviewVideoUpdatedAt { get; set; }
    }
}
