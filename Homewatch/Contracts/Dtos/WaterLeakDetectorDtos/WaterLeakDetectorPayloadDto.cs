using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.WaterLeakDetectorDtos
{
    public class WaterLeakDetectorPayloadDto
    {
        public Guid DeviceId { get; set; }

        public DateTime LoggedTimeUTC { get; set; }

        public int PayloadVersion { get; set; }

        public WaterLeakEvent Event { get; set; }

        public double BatteryStateOfChargePercent { get; set; }

        public double BatteryVoltage { get; set; }

        public double ChargeSenseVolts { get; set; }

        public double ChargeSenseVoltageThreshold { get; set; }

        public bool IsCharging { get; set; }

        public bool IsLeakActive { get; set; }

        public int BootCount { get; set; }

        public int? RopeResistanceKiloohms { get; set; }

        public int RopeSenseMillivolts { get; set; }

        override public string ToString()
        {
            return $"DeviceId: {DeviceId}, LoggedTimeUTC: {LoggedTimeUTC}, PayloadVersion: {PayloadVersion}, Event: {Event}, BatteryStateOfChargePercent: {BatteryStateOfChargePercent}, BatteryVoltage: {BatteryVoltage}, ChargeSenseVolts: {ChargeSenseVolts}, ChargeSenseVoltageThreshold: {ChargeSenseVoltageThreshold}, IsCharging: {IsCharging}, IsLeakActive: {IsLeakActive}, BootCount: {BootCount}, RopeResistanceKiloohms: {RopeResistanceKiloohms}, RopeSenseMillivolts: {RopeSenseMillivolts}";
        }
    }
}
