using System.Text.Json;

namespace SmokeAlarmMockClient.Configuration;

public class DetectorConfiguration
{
    private const string _chargeSenseProperty = "ChargeSense";
    private const decimal _minimumVolts = 0;
    private const decimal _maximumVolts = 6;
    private const decimal _toleranceVolts = 0.005m;

    public decimal ChargeSenseThresholdVolts { get; private set; } = 4;

    public bool TryApply(byte[] payload)
    {
        if (!TryReadChargeSense(payload, out var volts)
            || volts < _minimumVolts || volts > _maximumVolts
            || Math.Abs(volts - ChargeSenseThresholdVolts) < _toleranceVolts)
        {
            return false;
        }

        ChargeSenseThresholdVolts = Math.Round(volts, 2);

        return true;
    }

    private bool TryReadChargeSense(byte[] payload, out decimal volts)
    {
        volts = 0;

        try
        {
            using var configuration = JsonDocument.Parse(payload);

            return configuration.RootElement.ValueKind == JsonValueKind.Object
                && configuration.RootElement.TryGetProperty(_chargeSenseProperty, out var property)
                && property.ValueKind == JsonValueKind.Number
                && property.TryGetDecimal(out volts);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
