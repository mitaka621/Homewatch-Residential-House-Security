using ESP32MockClient.Configuration;
using MockDeviceConnection.Models;
using MockDeviceConnection.Services;
using System.Buffers.Binary;
using System.Text.Json;

namespace ESP32MockClient.Services;

public class SecureSessionService : IDisposable
{
    private const byte _commandVersion = 1;
    private const byte _commandResetSecurityAlarm = 1;
    private const byte _commandSaveNewConfig = 3;

    private readonly TimeSpan _reconnectDelay = TimeSpan.FromSeconds(5);
    private readonly VideoFrameLoader _frameLoader;
    private readonly CameraTelemetrySimulator _telemetrySimulator = new();
    private readonly SecureDeviceSession _session;

    private int _failedConnectionAttempts;

    private string? _pendingResolution;

    public SecureSessionService(VideoFrameLoader frameLoader)
    {
        _frameLoader = frameLoader;
        _session = new SecureDeviceSession(MockClientConfiguration.ServerTcpPort, Console.WriteLine);
        _session.MessageReceived += OnMessageReceived;
    }

    public async Task RunStreamingLoopAsync(PreprovisionCredentials credentials, CancellationToken ct)
    {
        var (width, height) = ParseResolution(MockClientConfiguration.Resolution);
        var frameCount = 0;
        var startTime = DateTime.UtcNow;

        while (!ct.IsCancellationRequested)
        {
            if (!_session.IsActive)
            {
                if (!_session.Start(credentials))
                {
                    _failedConnectionAttempts++;
                    _session.End();

                    Console.WriteLine($"[Stream] Retrying in {_reconnectDelay.TotalSeconds:0} seconds (failed attempts: {_failedConnectionAttempts})");

                    await Task.Delay(_reconnectDelay, ct);
                    continue;
                }

                _failedConnectionAttempts = 0;
                frameCount = 0;
                startTime = DateTime.UtcNow;
            }

            var pendingResolution = Interlocked.Exchange(ref _pendingResolution, null);

            if (pendingResolution != null && pendingResolution != MockClientConfiguration.Resolution)
            {
                MockClientConfiguration.Resolution = pendingResolution;
                (width, height) = ParseResolution(pendingResolution);

                _frameLoader.RestartVideo();
                _session.End();

                Console.WriteLine($"[Stream] Resolution changed to {pendingResolution}, reconnecting");
                continue;
            }

            var frame = _frameLoader.GetNextFrame();
            if (frame == null)
            {
                await Task.Delay(100, ct);
                continue;
            }

            if (!SendFrame(frame, width, height))
            {
                _session.End();
            }
            else
            {
                frameCount++;
                if (frameCount % 100 == 0)
                {
                    var fps = frameCount / (DateTime.UtcNow - startTime).TotalSeconds;
                    Console.WriteLine($"[Stream] {frameCount} frames ({fps:F1} fps)");
                }
            }

            _frameLoader.ReturnFrame();
            await Task.Delay(MockClientConfiguration.FrameDelayMs, ct);
        }

        _session.End();
    }

    public void Dispose()
    {
        _session.End();
    }

    private bool SendFrame(byte[] jpeg, uint width, uint height)
    {
        var telemetry = _telemetrySimulator.GetPayload(width, height);

        var plaintext = new byte[10 + telemetry.Length + jpeg.Length];
        BinaryPrimitives.WriteUInt32BigEndian(plaintext.AsSpan(0, 4), width);
        BinaryPrimitives.WriteUInt32BigEndian(plaintext.AsSpan(4, 4), height);
        BinaryPrimitives.WriteUInt16BigEndian(plaintext.AsSpan(8, 2), (ushort)telemetry.Length);
        Buffer.BlockCopy(telemetry, 0, plaintext, 10, telemetry.Length);
        Buffer.BlockCopy(jpeg, 0, plaintext, 10 + telemetry.Length, jpeg.Length);

        return _session.Send(plaintext);
    }

    private void OnMessageReceived(byte[] message)
    {
        if (message.Length >= 2 && message[0] == _commandVersion)
        {
            HandleCommand(message[1], message.AsSpan(2));
        }
    }

    private void HandleCommand(byte code, ReadOnlySpan<byte> payload)
    {
        switch (code)
        {
            case _commandResetSecurityAlarm:
                Console.WriteLine("[Command] Reset security alarm");
                break;
            case _commandSaveNewConfig:
                ApplyNewConfig(payload);
                break;
            default:
                Console.WriteLine($"[Command] Unknown code {code}");
                break;
        }
    }

    private void ApplyNewConfig(ReadOnlySpan<byte> payload)
    {
        try
        {
            using var config = JsonDocument.Parse(payload.ToArray());
            var root = config.RootElement;

            Console.WriteLine($"[Command] Save new config: {root.GetRawText()}");

            if (root.TryGetProperty("SensorResolutionWidth", out var widthElement)
                && root.TryGetProperty("SensorResolutionHeight", out var heightElement)
                && widthElement.TryGetInt32(out var width)
                && heightElement.TryGetInt32(out var height)
                && width > 0
                && height > 0)
            {
                Volatile.Write(ref _pendingResolution, $"{width}x{height}");
            }
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"[Command] Invalid config payload: {ex.Message}");
        }
    }

    private static (uint width, uint height) ParseResolution(string resolution)
    {
        var parts = resolution.Split('x');
        if (parts.Length == 2 && uint.TryParse(parts[0], out var width) && uint.TryParse(parts[1], out var height))
        {
            return (width, height);
        }

        return (1280, 720);
    }
}
