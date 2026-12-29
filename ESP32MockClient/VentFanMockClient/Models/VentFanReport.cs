using System.Buffers.Binary;
using System.Globalization;
using VentFanMockClient.Enums;

namespace VentFanMockClient.Models;

public class VentFanReport
{
    private const byte _version = 1;
    private const int _length = 11;
    private const short _invalidTemperature = short.MinValue;

    public required DoorState DoorState { get; init; }

    public required decimal? TemperatureCelsius { get; init; }

    public required ushort RevolutionsPerMinute { get; init; }

    public required ReportFlags Flags { get; init; }

    public required uint UptimeSeconds { get; init; }

    public bool HasSameStatus(VentFanReport other)
    {
        return DoorState == other.DoorState
            && Flags == other.Flags
            && TemperatureCelsius == other.TemperatureCelsius;
    }

    public byte[] Serialize()
    {
        var payload = new byte[_length];

        payload[0] = _version;
        payload[1] = (byte)DoorState;
        BinaryPrimitives.WriteInt16BigEndian(
            payload.AsSpan(2, 2),
            TemperatureCelsius == null ? _invalidTemperature : (short)Math.Round(TemperatureCelsius.Value * 100));
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(4, 2), RevolutionsPerMinute);
        payload[6] = (byte)Flags;
        BinaryPrimitives.WriteUInt32BigEndian(payload.AsSpan(7, 4), UptimeSeconds);

        return payload;
    }

    public override string ToString()
    {
        var temperature = TemperatureCelsius == null
            ? "no temperature"
            : string.Create(CultureInfo.InvariantCulture, $"{TemperatureCelsius:0.0} degrees");

        return $"door {DoorState}, {temperature}, {RevolutionsPerMinute} revolutions per minute, flags {Flags}, uptime {UptimeSeconds} seconds";
    }
}
