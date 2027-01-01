using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Core.Utilities
{
    public static class SmokeAlarmReportExtensions
    {
        private const double _fullBatteryPercent = 99;

        public static bool IsFire(this SmokeAlarmDetectorPayloadDto report)
        {
            return report.Event == SmokeAlarmEvent.FireAlarm && !report.IsTest;
        }

        public static bool IsAlarmBatteryLow(this SmokeAlarmDetectorPayloadDto report)
        {
            return report.Event == SmokeAlarmEvent.AlarmLowBatteryChirp;
        }

        public static bool IsDetectorBatteryLow(this SmokeAlarmDetectorPayloadDto report, double minimumPercent)
        {
            return !report.IsCharging && report.BatterySOCPercent <= minimumPercent;
        }

        public static bool IsDetectorOvercharged(this SmokeAlarmDetectorPayloadDto report, double maximumVoltage)
        {
            return report.IsCharging && report.BatteryVoltage > maximumVoltage;
        }

        public static bool IsDetectorCharged(this SmokeAlarmDetectorPayloadDto report)
        {
            return report.IsCharging && report.BatterySOCPercent >= _fullBatteryPercent;
        }

        public static SmokeAlarmStatus GetStatus(this SmokeAlarmOverviewDto alarm, TimeSpan? expectedCommunicationPeriod)
        {
            return alarm.LatestTelemetry switch
            {
                null => SmokeAlarmStatus.WaitingForReport,
                var report when report.IsFire() => SmokeAlarmStatus.FireDetected,
                var report when DateTime.UtcNow - report.LoggedTimeUTC > expectedCommunicationPeriod => SmokeAlarmStatus.NotReporting,
                var report when report.IsDetectorOvercharged(alarm.MaxVoltageOverchargeWarning) => SmokeAlarmStatus.DetectorOvercharged,
                var report when report.IsAlarmBatteryLow() => SmokeAlarmStatus.AlarmBatteryLow,
                var report when report.IsDetectorBatteryLow(alarm.MinBatterySOCForAlert) => SmokeAlarmStatus.DetectorBatteryLow,
                var report when report.IsDetectorCharged() => SmokeAlarmStatus.DetectorCharged,
                { IsCharging: true } => SmokeAlarmStatus.DetectorCharging,
                _ => SmokeAlarmStatus.AllClear
            };
        }
    }
}
