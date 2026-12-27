using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum DeviceTypeCategories
    {
        [Display(Name = "Camera")]
        Camera,

        [Display(Name = "Smoke Alarm")]
        SmokeAlarm,

        [Display(Name = "Water Leak")]
        WaterLeak,

        [Display(Name = "Environment Sensor")]
        EnvironmentSensor,

        [Display(Name = "Vent Fan")]
        VentFan,
    }
}
