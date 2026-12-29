using Homewatch.Contracts.Constants;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Infrastructure.Data.Entities
{
    public class VentFanGroup
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [MaxLength(50)]
        public required string Name { get; set; }

        public double StartTemperatureCelsius { get; set; } = VentFanGroupDefaults.StartTemperatureCelsius;

        public double StopTemperatureCelsius { get; set; } = VentFanGroupDefaults.StopTemperatureCelsius;

        public bool IsVentilating { get; set; }

        public DateTime CreatedAt { get; set; }

        public List<VentFanGroupMember> Members { get; set; } = [];
    }
}
