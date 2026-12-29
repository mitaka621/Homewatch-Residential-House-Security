using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum VentDoorState
    {
        [Display(Name = "Unknown")]
        Unknown = 0,

        [Display(Name = "Closed")]
        Closed = 1,

        [Display(Name = "Opening")]
        Opening = 2,

        [Display(Name = "Open")]
        Open = 3,

        [Display(Name = "Closing")]
        Closing = 4
    }
}
