using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos
{
    public class SmokeAlarmOverviewDto
    {
        public Guid DeviceId { get; set; }

        public string Name { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public SmokeAlarmTestInterval TestInterval { get; set; } = SmokeAlarmConfigurationDefaults.TestInterval;

        public DateTime? LastTestedAt { get; set; }

        public DateTime? NextTestTime => TestInterval switch
        {
            SmokeAlarmTestInterval.OneMonth => (LastTestedAt ?? CreatedAt).AddMonths(1),
            SmokeAlarmTestInterval.ThreeMonths => (LastTestedAt ?? CreatedAt).AddMonths(3),
            SmokeAlarmTestInterval.SixMonths => (LastTestedAt ?? CreatedAt).AddMonths(6),
            SmokeAlarmTestInterval.OneYear => (LastTestedAt ?? CreatedAt).AddYears(1),
            _ => null
        };

        public DateTime? TestReminderSentAt { get; set; }

        public double MinBatterySOCForAlert { get; set; } = SmokeAlarmConfigurationDefaults.MinBatterySOCForAlert;

        public double MaxVoltageOverchargeWarning { get; set; } = SmokeAlarmConfigurationDefaults.MaxVoltageOverchargeWarning;

        public SmokeAlarmDetectorPayloadDto? LatestTelemetry { get; set; }
    }
}
