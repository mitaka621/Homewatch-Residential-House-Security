using ESP32MockClient.Configuration;
using System.Buffers.Binary;

namespace ESP32MockClient.Services;

public class CameraTelemetrySimulator
{
    private const int _payloadLength = 44;
    private const byte _payloadVersion = 2;
    private const byte _nightFlag = 0x01;
    private const byte _lightSensorPresentFlag = 0x02;
    private const byte _allSensorsPresentFlags = 0x07;
    private const int _nightLightThreshold = 350;
    private const int _dayLightThreshold = 500;
    private const double _jpegBytesPerPixel = 0.06;
    private const double _encryptedKilobytesPerMillisecond = 8;

    private readonly TimeSpan _refreshInterval = TimeSpan.FromSeconds(5);
    private readonly Random _random = new();

    private byte[] _payload = [];
    private DateTime _refreshedAtUtc;
    private (uint Width, uint Height) _resolution;

    private double _sceneDetail = 1;
    private double _sentKilobytesPerMillisecond = 3.7;
    private double _temperatureCelsius = 27;
    private double _humidityPercent = 45;
    private bool _isNight;

    public byte[] GetPayload(uint width, uint height)
    {
        var now = DateTime.UtcNow;

        if (_resolution != (width, height) || now - _refreshedAtUtc >= _refreshInterval)
        {
            _resolution = (width, height);
            _refreshedAtUtc = now;
            _payload = CreatePayload();
        }

        return _payload;
    }

    private byte[] CreatePayload()
    {
        var payload = new byte[_payloadLength];

        payload[0] = _payloadVersion;

        WriteStreamStatistics(payload);
        WriteLight(payload);
        WriteClimate(payload);

        payload[41] = _allSensorsPresentFlags;

        return payload;
    }

    private void WriteStreamStatistics(byte[] payload)
    {
        _sceneDetail = Drift(_sceneDetail, 0.8, 1.2);
        _sentKilobytesPerMillisecond = Drift(_sentKilobytesPerMillisecond, 3, 4.5);

        var frameKilobytes = _resolution.Width * _resolution.Height * _jpegBytesPerPixel / 1024 * _sceneDetail;
        var encryptMilliseconds = frameKilobytes / _encryptedKilobytesPerMillisecond * GetRandom(0.95, 1.1);
        var sendMilliseconds = frameKilobytes / _sentKilobytesPerMillisecond;

        var sensorWaitMilliseconds = 1000.0 / MockClientConfiguration.TargetFps - encryptMilliseconds - sendMilliseconds;
        var captureMilliseconds = Math.Max(sensorWaitMilliseconds, 0) + GetRandom(1, 4);
        var bufferReadyPercent = sensorWaitMilliseconds > 0 ? GetRandom(2, 20) : GetRandom(88, 100);

        var framesPerSecond = 1000 / (captureMilliseconds + encryptMilliseconds + sendMilliseconds);

        WriteUnsignedShort(payload, 1, framesPerSecond * 10);
        WriteUnsignedShort(payload, 3, captureMilliseconds);
        WriteUnsignedShort(payload, 5, captureMilliseconds + GetRandom(8, 45));
        WriteUnsignedShort(payload, 7, encryptMilliseconds);
        WriteUnsignedShort(payload, 9, encryptMilliseconds * GetRandom(1.2, 1.6));
        WriteUnsignedShort(payload, 11, sendMilliseconds);
        WriteUnsignedShort(payload, 13, sendMilliseconds * GetRandom(1.5, 3.5));
        WriteUnsignedShort(payload, 15, frameKilobytes);
        WriteUnsignedShort(payload, 17, frameKilobytes * GetRandom(1.05, 1.25));

        payload[19] = (byte)bufferReadyPercent;

        WriteUnsignedInteger(payload, 20, framesPerSecond * _refreshInterval.TotalSeconds);
        WriteUnsignedInteger(payload, 24, GetFailureCount(0.02));
        WriteUnsignedInteger(payload, 28, GetFailureCount(0.03));
    }

    private void WriteLight(byte[] payload)
    {
        var hoursAfterSunrise = DateTime.Now.TimeOfDay.TotalHours - 6;
        var daylight = Math.Max(0, Math.Sin(hoursAfterSunrise / 12 * Math.PI));
        var lightSensorValue = 80 + daylight * 2800 + GetRandom(-40, 40);

        _isNight = lightSensorValue < (_isNight ? _dayLightThreshold : _nightLightThreshold);

        WriteShort(payload, 32, lightSensorValue);

        payload[34] = _isNight ? (byte)(_lightSensorPresentFlag | _nightFlag) : _lightSensorPresentFlag;
    }

    private void WriteClimate(byte[] payload)
    {
        _temperatureCelsius = Drift(_temperatureCelsius, 20, 35);
        _humidityPercent = Drift(_humidityPercent, 35, 60);

        WriteShort(payload, 35, _temperatureCelsius * 100);
        WriteUnsignedShort(payload, 37, _humidityPercent * 100);
        WriteShort(payload, 39, GetDewPointCelsius() * 100);
    }

    private double GetDewPointCelsius()
    {
        var saturation = Math.Log(_humidityPercent / 100) + 17.62 * _temperatureCelsius / (243.12 + _temperatureCelsius);

        return 243.12 * saturation / (17.62 - saturation);
    }

    private double Drift(double value, double minimum, double maximum)
    {
        var largestStep = (maximum - minimum) * 0.08;

        return Math.Clamp(value + GetRandom(-largestStep, largestStep), minimum, maximum);
    }

    private int GetFailureCount(double probability)
    {
        return _random.NextDouble() < probability ? _random.Next(1, 3) : 0;
    }

    private double GetRandom(double minimum, double maximum)
    {
        return minimum + _random.NextDouble() * (maximum - minimum);
    }

    private void WriteUnsignedShort(byte[] payload, int offset, double value)
    {
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(offset), (ushort)Math.Round(value));
    }

    private void WriteShort(byte[] payload, int offset, double value)
    {
        BinaryPrimitives.WriteInt16BigEndian(payload.AsSpan(offset), (short)Math.Round(value));
    }

    private void WriteUnsignedInteger(byte[] payload, int offset, double value)
    {
        BinaryPrimitives.WriteUInt32BigEndian(payload.AsSpan(offset), (uint)Math.Round(value));
    }
}
