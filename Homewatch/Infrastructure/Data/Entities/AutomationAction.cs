using Homewatch.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    public class AutomationAction
    {
        [Key]
        public Guid Id { get; set; }

        public Guid DeviceId { get; set; }
        [ForeignKey(nameof(DeviceId))]
        public Device Device { get; set; } = null!;

        public AutomationEvent Event { get; set; }

        public int Position { get; set; }

        public AutomationActionType ActionType { get; set; }

        public Guid TargetDeviceId { get; set; }
        [ForeignKey(nameof(TargetDeviceId))]
        [DeleteBehavior(DeleteBehavior.Restrict)]
        public Device TargetDevice { get; set; } = null!;
    }
}
