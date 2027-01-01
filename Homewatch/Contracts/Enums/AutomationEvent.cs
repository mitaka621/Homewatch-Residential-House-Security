using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum AutomationEvent
    {
        [Display(Name = "Fire detected")]
        FireDetected = 0,

        [Display(Name = "Fire cleared")]
        FireCleared = 1
    }
}
