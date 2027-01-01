using Homewatch.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    [Index(nameof(LoggedTimeUTC))]
    [Index(nameof(DeviceId), nameof(EventType), nameof(LoggedTimeUTC))]
    public class SmokeAlarmEventRecord
    {
        [Key]
        public Guid Id { get; set; }

        public Guid? DeviceId { get; set; }
        [ForeignKey(nameof(DeviceId))]
        [DeleteBehavior(DeleteBehavior.Cascade)]
        public Device? Device { get; set; }

        public DateTime LoggedTimeUTC { get; set; }

        public SmokeAlarmEventType EventType { get; set; }

        public int? SoundedAlarmCount { get; set; }

        public int? TestedAlarmCount { get; set; }
    }
}
