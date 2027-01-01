using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Constants
{
    public static class SmokeAlarmConfigurationDefaults
    {
        public const double MinBatterySOCForAlert = 10;

        public const double ChargeSenseVoltageThreashold = 4.0;

        public const double MaxVoltageOverchargeWarning = 4.3;

        public const SmokeAlarmTestInterval TestInterval = SmokeAlarmTestInterval.ThreeMonths;

        public const RetentionPeriod TelemetryRetention = RetentionPeriod.TwoYears;
    }
}
