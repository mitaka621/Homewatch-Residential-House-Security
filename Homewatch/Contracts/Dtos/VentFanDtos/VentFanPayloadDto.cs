using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.VentFanDtos
{
    public class VentFanPayloadDto
    {
        public Guid DeviceId { get; set; }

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
