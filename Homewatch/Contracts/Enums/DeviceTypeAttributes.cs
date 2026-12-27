using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    [Flags]
    public enum DeviceTypeAttributes
    {
        None = 0,

        [Display(Name = "Mock", Description = "Simulated by software, there is no real device.")]
        Mock = 1 << 0,

        [Display(Name = "Battery powered", Description = "Runs on a battery instead of a power supply.")]
        BatteryPowered = 1 << 1,

        [Display(Name = "Outdoor use", Description = "Made to be mounted outside.")]
        OutdoorUse = 1 << 2,

        [Display(Name = "Sounds the alarm", Description = "Its own speaker or buzzer sounds when the alarm is triggered.")]
        AlarmSound = 1 << 3,

        [Display(Name = "Tamper detection", Description = "Notices when its case is opened or when it is moved.")]
        TamperDetection = 1 << 4,

        [Display(Name = "External antenna", Description = "Uses an external Wi-Fi antenna for a longer range.")]
        ExternalAntenna = 1 << 5
    }
}
