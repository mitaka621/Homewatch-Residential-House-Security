using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;

namespace Homewatch.Infrastructure.Data.Entities
{
    public class SmokeAlarmDetectorConfiguration : DeviceWithBatteryBaseConfiguration
    {
        public SmokeAlarmTestInterval TestInterval { get; set; } = SmokeAlarmConfigurationDefaults.TestInterval;

        public DateTime? LastTestedAt { get; set; }

        public DateTime? TestReminderSentAt { get; set; }
    }
}
