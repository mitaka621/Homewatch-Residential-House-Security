using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum SmokeAlarmTestInterval
    {
        [Display(Name = "Never")]
        Never = 0,

        [Display(Name = "1 Month")]
        OneMonth = 1,

        [Display(Name = "3 Months")]
        ThreeMonths = 2,

        [Display(Name = "6 Months")]
        SixMonths = 3,

        [Display(Name = "1 Year")]
        OneYear = 4
    }
}
