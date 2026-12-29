using Homewatch.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    [Index(nameof(DeviceId), nameof(LoggedTimeUTC))]
    public class VentFanTelemetry
    {
        [Key]
        public Guid Id { get; set; }

        public Guid DeviceId { get; set; }
        [ForeignKey(nameof(DeviceId))]
        public Device Device { get; set; } = null!;

        public DateTime LoggedTimeUTC { get; set; }

        public long UptimeSeconds { get; set; }

        public VentDoorState DoorState { get; set; }

        public bool IsDoorPositionAbnormal { get; set; }

        public bool IsLimitSwitchEngaged { get; set; }

        public bool IsFanRunning { get; set; }

        public bool IsFanJammed { get; set; }

        public int FanRevolutionsPerMinute { get; set; }

        public double? TemperatureCelsius { get; set; }

        public bool IsAlarmSounding { get; set; }

        public bool IsControlledLocally { get; set; }
    }
}
