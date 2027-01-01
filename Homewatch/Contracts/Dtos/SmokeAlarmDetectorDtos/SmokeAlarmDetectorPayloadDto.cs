using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos
{
    public class SmokeAlarmDetectorPayloadDto
    {
        public Guid DeviceId { get; set; }

        public DateTime LoggedTimeUTC { get; set; }

        public int PayloadVersion { get; set; }

        public SmokeAlarmEvent Event { get; set; }

        public bool IsTest { get; set; }

        public double BatterySOCPercent { get; set; }

        public double BatteryVoltage { get; set; }

        public double ChargingSenseVolts { get; set; }

        public double ChargeSenseVoltageThreashold { get; set; }

        public bool IsCharging { get; set; }

        public int BootCount { get; set; }

        public int DetectedAlarmBeepCount { get; set; }

        override public string ToString()
        {
            return $"DeviceId: {DeviceId}, LoggedTimeUTC: {LoggedTimeUTC}, PayloadVersion: {PayloadVersion}, Event: {Event}, IsTest: {IsTest}, BatterySOCPercent: {BatterySOCPercent}, BatteryVoltage: {BatteryVoltage}, ChargeSenseVoltageThreashold: {ChargeSenseVoltageThreashold}, IsCharging: {IsCharging}, BootCount: {BootCount}, DetectedAlarmBeepCount: {DetectedAlarmBeepCount}";
        }
    }
}
