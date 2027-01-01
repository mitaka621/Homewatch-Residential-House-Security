using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum SmokeAlarmEventType
    {
        [Display(Name = "Fire detected")]
        FireDetected = 0,

        [Display(Name = "Fire cleared")]
        FireCleared = 1,

        [Display(Name = "Alarm battery low")]
        AlarmBatteryLow = 2,

        [Display(Name = "Detector battery low")]
        DetectorBatteryLow = 3,

        [Display(Name = "Detector charging")]
        DetectorCharging = 4,

        [Display(Name = "Detector charged")]
        DetectorCharged = 5,

        [Display(Name = "Detector overcharged")]
        DetectorOvercharged = 6,

        [Display(Name = "Testing passed")]
        TestPassed = 7,

        [Display(Name = "Testing failed")]
        TestFailed = 8
    }
}
