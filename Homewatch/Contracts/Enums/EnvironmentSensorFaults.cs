namespace Homewatch.Contracts.Enums
{
    //the values are the bit positions in the SEN55 device status register
    [Flags]
    public enum EnvironmentSensorFaults : uint
    {
        None = 0,
        FanBlocked = 1u << 4,
        Laser = 1u << 5,
        TemperatureAndHumidity = 1u << 6,
        GasSensor = 1u << 7,
        FanSpeed = 1u << 21
    }
}
