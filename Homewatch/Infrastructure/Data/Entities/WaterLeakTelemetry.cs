using Homewatch.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    [Index(nameof(LoggedTimeUTC))]
    public class WaterLeakTelemetry
    {
        [Key]
        public Guid Id { get; set; }

        public DateTime LoggedTimeUTC { get; set; }

        public WaterLeakEvent Event { get; set; }

        public double BatteryStateOfChargePercent { get; set; }

        public double BatteryVoltage { get; set; }

        public double ChargeSenseVolts { get; set; }

        public bool IsCharging { get; set; }

        public bool IsLeakActive { get; set; }

        public int BootCount { get; set; }

        public int? RopeResistanceKiloohms { get; set; }

        public int RopeSenseMillivolts { get; set; }

        public Guid DeviceId { get; set; }
        [ForeignKey(nameof(DeviceId))]
        public Device Device { get; set; } = null!;
    }
}
