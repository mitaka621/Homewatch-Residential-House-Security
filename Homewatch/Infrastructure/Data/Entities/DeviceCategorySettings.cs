using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    public class DeviceCategorySettings
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public DeviceTypeCategories DeviceCategory { get; set; }

        public CommunicationPeriod ExpectedCommunicationPeriod { get; set; } = DeviceCategorySettingsDefaults.ExpectedCommunicationPeriod;

        public MissedCommunicationAction MissedCommunicationAction { get; set; } = DeviceCategorySettingsDefaults.MissedCommunicationAction;

        public RetentionPeriod TelemetryRetention { get; set; } = DeviceCategorySettingsDefaults.TelemetryRetention;

        [MaxLength(500)]
        public string? PreviewVideoName { get; set; }

        public DateTime? PreviewVideoUpdatedAt { get; set; }
    }
}
