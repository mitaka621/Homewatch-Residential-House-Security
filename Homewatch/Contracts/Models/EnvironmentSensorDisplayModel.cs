using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public class EnvironmentSensorDisplayModel : DeviceDisplayModel
    {
        public double? TemperatureCelsius { get; set; }

        public double? HumidityPercent { get; set; }

        public double? CarbonDioxidePartsPerMillion { get; set; }

        public double? ParticleMassPm2p5 { get; set; }

        public EnvironmentAlerts ActiveAlerts { get; set; }

        public DateTime? LatestCommunicationTime { get; set; }
    }
}
