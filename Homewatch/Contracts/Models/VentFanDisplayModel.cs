using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public class VentFanDisplayModel : DeviceDisplayModel
    {
        public VentFanType FanType { get; set; }

        public VentDoorState? DoorState { get; set; }

        public bool IsDoorPositionAbnormal { get; set; }

        public bool? IsFanRunning { get; set; }

        public bool IsFanJammed { get; set; }

        public int? FanRevolutionsPerMinute { get; set; }

        public double? TemperatureCelsius { get; set; }

        public DateTime? LatestCommunicationTime { get; set; }
    }
}
