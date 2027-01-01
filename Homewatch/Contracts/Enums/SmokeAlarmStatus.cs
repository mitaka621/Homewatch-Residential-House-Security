using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum SmokeAlarmStatus
    {
        [Display(Name = "Waiting for the first report")]
        WaitingForReport,

        [Display(Name = "Not reporting")]
        NotReporting,

        [Display(Name = "Fire detected")]
        FireDetected,

        [Display(Name = "Disconnect the charger now")]
        DetectorOvercharged,

        [Display(Name = "Replace the alarm battery")]
        AlarmBatteryLow,

        [Display(Name = "Charge the detector")]
        DetectorBatteryLow,

        [Display(Name = "Detector charging")]
        DetectorCharging,

        [Display(Name = "Detector charged")]
        DetectorCharged,

        [Display(Name = "All clear")]
        AllClear
    }
}
