namespace Homewatch.Contracts.Models
{
    public class WaterLeakDisplayModel : DeviceDisplayModel
    {
        public double BatteryStateOfChargePercent { get; set; }

        public double BatteryVoltage { get; set; }

        public int BootCount { get; set; }

        public bool IsLeakActive { get; set; }

        public int? RopeResistanceKiloohms { get; set; }

        public int RopeSenseMillivolts { get; set; }

        public DateTime LatestCommunicationTime { get; set; }
    }
}
