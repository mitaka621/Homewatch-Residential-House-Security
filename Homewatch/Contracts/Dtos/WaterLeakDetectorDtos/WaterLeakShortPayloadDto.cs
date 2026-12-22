namespace Homewatch.Contracts.Dtos.WaterLeakDetectorDtos
{
    public class WaterLeakShortPayloadDto
    {
        public double BatteryStateOfChargePercent { get; set; }

        public double BatteryVoltage { get; set; }

        public int BootCount { get; set; }

        public bool IsLeakActive { get; set; }

        public int? RopeResistanceKiloohms { get; set; }

        public int RopeSenseMillivolts { get; set; }

        public DateTime LoggedTimeUTC { get; set; }
    }
}
