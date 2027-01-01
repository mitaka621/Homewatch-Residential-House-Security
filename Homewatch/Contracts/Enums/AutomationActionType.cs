using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum AutomationActionType
    {
        [Display(Name = "Lights on")]
        TurnOnLights = 100,

        [Display(Name = "Light color")]
        SetLightColor = 101,

        [Display(Name = "Light animation")]
        SetLightAnimation = 102,

        [Display(Name = "Lights off")]
        TurnOffLights = 103,

        [Display(Name = "Cut power")]
        CutPower = 104,

        [Display(Name = "Restore power")]
        RestorePower = 105
    }
}
