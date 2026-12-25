namespace Homewatch.Contracts.Enums
{
    public enum EnvironmentSensorCommand : byte
    {
        StartFanCleaning = 3,

        ClearSensorFaults = 4,

        RestartSensors = 5,

        RunCarbonDioxideSelfTest = 6
    }
}
