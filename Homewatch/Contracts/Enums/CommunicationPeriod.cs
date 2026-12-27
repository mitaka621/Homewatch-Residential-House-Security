using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum CommunicationPeriod
    {
        [Display(Name = "Do not check")]
        DoNotCheck,

        [Display(Name = "1 Minute")]
        OneMinute,

        [Display(Name = "5 Minutes")]
        FiveMinutes,

        [Display(Name = "15 Minutes")]
        FifteenMinutes,

        [Display(Name = "30 Minutes")]
        ThirtyMinutes,

        [Display(Name = "1 Hour")]
        OneHour,

        [Display(Name = "6 Hours")]
        SixHours,

        [Display(Name = "12 Hours")]
        TwelveHours,

        [Display(Name = "1 Day")]
        OneDay,

        [Display(Name = "2 Days")]
        TwoDays,

        [Display(Name = "3 Days")]
        ThreeDays,

        [Display(Name = "1 Week")]
        OneWeek
    }
}
