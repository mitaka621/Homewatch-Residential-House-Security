using Homewatch.Contracts.Constants;

namespace Homewatch.Contracts.Models
{
    public class SecuritySettingsModel
    {
        public int SecurityMinFps { get; set; } = SystemSettingsDefaults.SecurityMinFps;

        public double SecurityMaxTemperatureC { get; set; } = SystemSettingsDefaults.SecurityMaxTemperatureC;

        public double SecurityMaxHumidityPercent { get; set; } = SystemSettingsDefaults.SecurityMaxHumidityPercent;
    }
}
