using Homewatch.Contracts.Enums;
using Microsoft.AspNetCore.Components.Forms;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Models
{
    public class CreateDeviceTypeModel
    {
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000, MinimumLength = 0, ErrorMessage = "Description must be between 1 and 1000 characters.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required.")]
        [EnumDataType(typeof(DeviceTypeCategories), ErrorMessage = "Category is not a recognized value.")]
        public DeviceTypeCategories DeviceCategory { get; set; }

        public DeviceTypeAttributes Attributes { get; set; }

        [StringLength(100, ErrorMessage = "Main board must be at most 100 characters.")]
        public string? MainBoard { get; set; }

        public IBrowserFile? IconFile { get; set; }
    }
}
