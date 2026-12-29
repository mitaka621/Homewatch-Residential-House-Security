namespace Homewatch.Contracts.Models
{
    public class DevicesByTypeDisplayModel
    {
        public Dictionary<DeviceTypeDisplayModel, List<CameraDisplayModel>> Cameras { get; set; } = new Dictionary<DeviceTypeDisplayModel, List<CameraDisplayModel>>();

        public Dictionary<DeviceTypeDisplayModel, List<SmokeAlarmDisplayModel>> SmokeAlarms { get; set; } = new Dictionary<DeviceTypeDisplayModel, List<SmokeAlarmDisplayModel>>();

        public Dictionary<DeviceTypeDisplayModel, List<WaterLeakDisplayModel>> WaterLeakDetectors { get; set; } = new Dictionary<DeviceTypeDisplayModel, List<WaterLeakDisplayModel>>();

        public Dictionary<DeviceTypeDisplayModel, List<EnvironmentSensorDisplayModel>> EnvironmentSensors { get; set; } = new Dictionary<DeviceTypeDisplayModel, List<EnvironmentSensorDisplayModel>>();

        public Dictionary<DeviceTypeDisplayModel, List<VentFanDisplayModel>> VentFans { get; set; } = new Dictionary<DeviceTypeDisplayModel, List<VentFanDisplayModel>>();
    }
}
