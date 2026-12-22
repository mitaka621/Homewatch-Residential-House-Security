using Homewatch.Contracts.Constants;

namespace Homewatch.Contracts.Dtos.WaterLeakDetectorDtos
{
    public class WaterLeakConfigurationDto
    {
        public Guid DeviceId { get; set; }

        public string DeviceName { get; set; } = null!;

        public double MinimumBatteryStateOfChargeForAlert { get; set; } = WaterLeakConfigurationDefaults.MinimumBatteryStateOfChargeForAlert;

        public double ChargeSenseVoltageThreshold { get; set; } = WaterLeakConfigurationDefaults.ChargeSenseVoltageThreshold;

        public double MaximumVoltageOverchargeWarning { get; set; } = WaterLeakConfigurationDefaults.MaximumVoltageOverchargeWarning;
    }
}
