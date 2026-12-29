using Homewatch.Contracts.Enums;
using MudBlazor;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Models
{
    public class VentFanConfigurationModel
    {
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Device name must be between 1 and 100 characters.")]
        [Label("Device Name")]
        public string DeviceName { get; set; } = string.Empty;

        public Guid DeviceId { get; set; }

        [EnumDataType(typeof(VentFanType))]
        public VentFanType FanType { get; set; }
    }
}
