using SmokeAlarmMockClient.Enums;
using System.Buffers.Binary;
using System.Globalization;

namespace SmokeAlarmMockClient.Models;

public class SmokeAlarmReport
{
    private const byte _version = 1;
    private const int _length = 15;

    public required DetectorEvent Event { get; init; }

    public required decimal BatteryPercent { get; init; }

    public required decimal BatteryVolts { get; init; }

    public required ReportFlags Flags { get; init; }

    public required uint BootCount { get; init; }

    public required int BeepCount { get; init; }

    public required decimal ChargeSenseVolts { get; init; }

    public required decimal ChargeSenseThresholdVolts { get; init; }

    public byte[] Serialize()
    {
        var payload = new byte[_length];

        payload[0] = _version;
        payload[1] = (byte)Event;
        payload[2] = (byte)Math.Round(BatteryPercent);
        WriteMillivolts(payload.AsSpan(3, 2), BatteryVolts);
        payload[5] = (byte)Flags;
        BinaryPrimitives.WriteUInt32BigEndian(payload.AsSpan(6, 4), BootCount);
        payload[10] = (byte)Math.Min(BeepCount, byte.MaxValue);
        WriteMillivolts(payload.AsSpan(11, 2), ChargeSenseVolts);
        WriteMillivolts(payload.AsSpan(13, 2), ChargeSenseThresholdVolts);

        return payload;
    }

    public override string ToString()
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{Event}, beep count {BeepCount}, battery {BatteryPercent:0} percent at {BatteryVolts:0.00} volts, flags {Flags}");
    }

    private void WriteMillivolts(Span<byte> destination, decimal volts)
    {
        BinaryPrimitives.WriteUInt16BigEndian(destination, (ushort)Math.Round(volts * 1000));
    }
}
