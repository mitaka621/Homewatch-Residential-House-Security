using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Enums
{
    public enum MissedCommunicationAction
    {
        [Display(Name = "Send a notification")]
        SendNotification,

        [Display(Name = "Trigger the alarm")]
        TriggerAlarm
    }
}
