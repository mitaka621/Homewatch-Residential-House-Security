using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    public class VentFanGroupMember
    {
        [Key]
        public Guid DeviceId { get; set; }
        [ForeignKey(nameof(DeviceId))]
        public Device Device { get; set; } = null!;

        public Guid GroupId { get; set; }
        [ForeignKey(nameof(GroupId))]
        public VentFanGroup Group { get; set; } = null!;

        public int Position { get; set; }
    }
}
