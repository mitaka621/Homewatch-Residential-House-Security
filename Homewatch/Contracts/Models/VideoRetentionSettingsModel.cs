using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public class VideoRetentionSettingsModel
    {
        public RetentionPeriod EncodedVideoRetention { get; set; } = SystemSettingsDefaults.EncodedVideoRetention;

        public RetentionPeriod CameraChunkRetention { get; set; } = SystemSettingsDefaults.CameraChunkRetention;
    }
}
