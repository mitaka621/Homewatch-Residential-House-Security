namespace VentFanMockClient.Enums;

public enum DeviceCommand : byte
{
    None = 0,
    SaveNewConfiguration = 3,
    RunDeviceSpecificCommand = 5
}
