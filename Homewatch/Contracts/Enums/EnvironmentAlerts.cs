namespace Homewatch.Contracts.Enums
{
    [Flags]
    public enum EnvironmentAlerts
    {
        None = 0,
        TemperatureLow = 1,
        TemperatureHigh = 2,
        HumidityLow = 4,
        HumidityHigh = 8,
        CarbonDioxideHigh = 16,
        ParticleMassPm2p5High = 32,
        ParticleMassPm10High = 64,
        VolatileOrganicCompoundsHigh = 128,
        NitrogenOxidesHigh = 256
    }
}
