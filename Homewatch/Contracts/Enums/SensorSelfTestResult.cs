using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum SensorSelfTestResult : byte
    {
        [Display(Name = "Not run since the device started")]
        NotRun = 0,

        [Display(Name = "Passed")]
        Passed = 1,

        [Display(Name = "Failed")]
        Failed = 2
    }
}
