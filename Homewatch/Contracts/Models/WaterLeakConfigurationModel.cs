using Homewatch.Contracts.Constants;
using MudBlazor;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Contracts.Models
{
    public class WaterLeakConfigurationModel
    {
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Device name must be between 1 and 100 characters.")]
        [Label("Device Name")]
        public string DeviceName { get; set; } = string.Empty;

        public Guid DeviceId { get; set; }

        [Range(1, 99, ErrorMessage = "Minimum battery state of charge for alert must be between 1 and 99.")]
        [Label("Minimum Battery State of Charge for Alert")]
        public double MinimumBatteryStateOfChargeForAlert { get; set; } = WaterLeakConfigurationDefaults.MinimumBatteryStateOfChargeForAlert;

        [Range(1, 5.5, ErrorMessage = "Charge sense voltage threshold must be between 1 and 5.5.")]
        [Label("Charge Sense Voltage Threshold")]
        public double ChargeSenseVoltageThreshold { get; set; } = WaterLeakConfigurationDefaults.ChargeSenseVoltageThreshold;

        [Range(4, 5, ErrorMessage = "Maximum voltage for the overcharge warning must be between 4 and 5.")]
        [Label("Maximum battery voltage for overcharge warning")]
        public double MaximumVoltageOverchargeWarning { get; set; } = WaterLeakConfigurationDefaults.MaximumVoltageOverchargeWarning;
    }
}
