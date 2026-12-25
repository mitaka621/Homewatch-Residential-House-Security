using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.EnvironmentSensorDtos
{
    public class EnvironmentSensorInformationDto
    {
        public string ProductName { get; set; } = string.Empty;

        public string SerialNumber { get; set; } = string.Empty;

        public string FirmwareVersion { get; set; } = string.Empty;

        public string HardwareVersion { get; set; } = string.Empty;

        //empty when the sensor has not answered since the device started
        public string CarbonDioxideSensorSerialNumber { get; set; } = string.Empty;

        public SensorSelfTestResult CarbonDioxideSelfTestResult { get; set; }

        public bool IsFanCleaningActive { get; set; }

        public uint FanCleaningIntervalSeconds { get; set; }

        public double TemperatureOffsetCelsius { get; set; }

        public int AltitudeMeters { get; set; }

        public bool IsAutomaticSelfCalibrationEnabled { get; set; }
    }
}
