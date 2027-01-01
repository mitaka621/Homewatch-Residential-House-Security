using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos
{
    public class SmokeAlarmEventDto
    {
        public Guid Id { get; set; }

        public Guid? DeviceId { get; set; }

        public string DeviceName { get; set; } = string.Empty;

        public DateTime LoggedTimeUTC { get; set; }

        public SmokeAlarmEventType EventType { get; set; }

        public int? SoundedAlarmCount { get; set; }

        public int? TestedAlarmCount { get; set; }
    }
}
