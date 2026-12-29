using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum VentFanType
    {
        [Display(Name = "Exhaust")]
        Exhaust = 0,

        [Display(Name = "Intake")]
        Intake = 1
    }
}
