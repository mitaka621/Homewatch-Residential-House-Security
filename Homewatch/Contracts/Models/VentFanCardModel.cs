using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public class VentFanCardModel
    {
        public Guid DeviceId { get; set; }

        public string Name { get; set; } = string.Empty;

        public VentFanType FanType { get; set; }

        public Guid? GroupId { get; set; }

        public bool IsMaster { get; set; }
    }
}
