using ESP32MockClient.Configuration;
using ESP32MockClient.Models;
using Org.BouncyCastle.Crypto.Kems;
using Org.BouncyCastle.Crypto.Parameters;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ESP32MockClient.Services;

public class SecureSessionService : IDisposable
{
    private const string _streamDomainTag = "CAMPR-STREAM-V2";
    private const string _streamHkdfInfo = "CAMPR-STREAM-V2-derived";
    private const int _handshakeTimeoutMs = 10000;
    private const int _mlKemEncapsulationKeyLength = 1184;
    private const int _mlKemCiphertextLength = 1088;
    private const int _mlKemSharedSecretLength = 32;
    private const int _serverHelloLength = 32 + 65 + _mlKemEncapsulationKeyLength + 64;
    private const int _maxCommandCipherBytes = 4096;
    private const byte _commandVersion = 1;
    private const byte _commandResetSecurityAlarm = 1;
    private const byte _commandSaveNewConfig = 3;

    private readonly TimeSpan _reconnectDelay = TimeSpan.FromSeconds(5);
    private readonly VideoFrameLoader _frameLoader;

    private TcpClient? _tcpClient;
    private NetworkStream? _stream;
    private AesGcm? _aesGcm;
    private AesGcm? _downstreamAesGcm;

    private byte[] _deviceIdRaw = [];
    private byte[] _ivBase = [];
    private byte[] _downstreamIvBase = [];
    private byte[] _sessionId = [];
    private ulong _seq;
    private ulong _receiveSeq;

    private CancellationTokenSource? _receiveCts;
    private Task? _receiveTask;

    private int _failedConnectionAttempts;

    private string? _pendingResolution;

    public SecureSessionService(VideoFrameLoader frameLoader)
    {
        _frameLoader = frameLoader;
    }

    public async Task RunStreamingLoopAsync(PreprovisionCredentials credentials, CancellationToken ct)
    {
        var (width, height) = ParseResolution(MockClientConfiguration.Resolution);
        var frameCount = 0;
        var startTime = DateTime.UtcNow;

        while (!ct.IsCancellationRequested)
        {
            if (!IsSessionActive())
            {
                if (!StartSession(credentials))
                {
                    _failedConnectionAttempts++;
                    EndSession();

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
                EndSession();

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
                EndSession();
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

        EndSession();
    }

    public void Dispose()
    {
        EndSession();
    }

    private bool StartSession(PreprovisionCredentials credentials)
    {
        try
        {
            _tcpClient = new TcpClient { NoDelay = true };
            _tcpClient.Connect(credentials.ServerIp, MockClientConfiguration.ServerTcpPort);
            _stream = _tcpClient.GetStream();
            _stream.ReadTimeout = _handshakeTimeoutMs;

            if (!PerformHandshake(credentials))
            {
                Console.WriteLine("[Stream] Handshake failed");
                return false;
            }

            _stream.ReadTimeout = Timeout.Infinite;
            StartReceiveLoop();

            Console.WriteLine("[Stream] Secure session established");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Stream] Connection failed: {ex.Message}");
            return false;
        }
    }

    private bool PerformHandshake(PreprovisionCredentials credentials)
    {
        if (_stream == null)
        {
            return false;
        }

        _deviceIdRaw = Convert.FromHexString(credentials.DeviceId.ToString("N"));

        WriteAll(_deviceIdRaw);

        var serverHello = ReadExact(_serverHelloLength);
        var nonceServer = serverHello[..32];
        var ephemeralServerPub = serverHello[32..97];
        var mlKemEncapsulationKey = serverHello[97..(97 + _mlKemEncapsulationKeyLength)];
        var serverSignature = serverHello[(97 + _mlKemEncapsulationKeyLength)..];

        if (ephemeralServerPub[0] != 0x04)
        {
            Console.WriteLine("[Stream] Server ephemeral public key format invalid");
            return false;
        }

        var domain = DomainWithNullTerminator(_streamDomainTag);

        var serverSignatureHash = SHA256.HashData(
            Concat(domain, _deviceIdRaw, nonceServer, ephemeralServerPub, mlKemEncapsulationKey));
        if (!VerifyServerSignature(credentials.ServerIdentityPublicKey, serverSignatureHash, serverSignature))
        {
            Console.WriteLine("[Stream] Server signature INVALID");
            return false;
        }

        using var deviceEcdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var ephemeralDevicePub = ExportUncompressedPublicKey(deviceEcdh);
        var ecdhSecret = DeriveSharedSecret(deviceEcdh, ephemeralServerPub);

        var (mlKemCiphertext, mlKemSharedSecret) = EncapsulateMlKem(mlKemEncapsulationKey);
        var hybridSecret = Concat(ecdhSecret, mlKemSharedSecret);
        CryptographicOperations.ZeroMemory(ecdhSecret);
        CryptographicOperations.ZeroMemory(mlKemSharedSecret);

        var nonceDevice = RandomNumberGenerator.GetBytes(32);

        var deviceSignatureHash = SHA256.HashData(
            Concat(domain, _deviceIdRaw, nonceServer, nonceDevice, ephemeralServerPub, mlKemEncapsulationKey, ephemeralDevicePub, mlKemCiphertext));
        var deviceSignature = SignDeviceHello(credentials.PrivateKey, deviceSignatureHash);

        WriteAll(Concat(nonceDevice, ephemeralDevicePub, mlKemCiphertext, deviceSignature));

        var salt = Concat(nonceServer, nonceDevice);
        var info = Concat(Encoding.ASCII.GetBytes(_streamHkdfInfo), deviceSignatureHash);
        var keyMaterial = HKDF.DeriveKey(HashAlgorithmName.SHA256, hybridSecret, 32 + 4 + 16 + 32 + 4, salt, info);
        CryptographicOperations.ZeroMemory(hybridSecret);

        var sessionKey = keyMaterial[..32];
        _ivBase = keyMaterial[32..36];
        _sessionId = keyMaterial[36..52];
        var downstreamKey = keyMaterial[52..84];
        _downstreamIvBase = keyMaterial[84..88];
        _seq = 0;
        _receiveSeq = 0;

        _aesGcm?.Dispose();
        _aesGcm = new AesGcm(sessionKey, 16);

        _downstreamAesGcm?.Dispose();
        _downstreamAesGcm = new AesGcm(downstreamKey, 16);

        return true;
    }

    private bool SendFrame(byte[] jpeg, uint width, uint height)
    {
        if (_stream == null || _aesGcm == null)
        {
            return false;
        }

        try
        {
            var telemetry = BuildTelemetry();

            var plaintext = new byte[10 + telemetry.Length + jpeg.Length];
            BinaryPrimitives.WriteUInt32BigEndian(plaintext.AsSpan(0, 4), width);
            BinaryPrimitives.WriteUInt32BigEndian(plaintext.AsSpan(4, 4), height);
            BinaryPrimitives.WriteUInt16BigEndian(plaintext.AsSpan(8, 2), (ushort)telemetry.Length);
            Buffer.BlockCopy(telemetry, 0, plaintext, 10, telemetry.Length);
            Buffer.BlockCopy(jpeg, 0, plaintext, 10 + telemetry.Length, jpeg.Length);

            _seq++;

            var iv = new byte[12];
            Buffer.BlockCopy(_ivBase, 0, iv, 0, 4);
            BinaryPrimitives.WriteUInt64BigEndian(iv.AsSpan(4, 8), _seq);

            var aad = new byte[16 + 16 + 8];
            Buffer.BlockCopy(_sessionId, 0, aad, 0, 16);
            Buffer.BlockCopy(_deviceIdRaw, 0, aad, 16, 16);
            BinaryPrimitives.WriteUInt64BigEndian(aad.AsSpan(32, 8), _seq);

            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[16];
            _aesGcm.Encrypt(iv, plaintext, ciphertext, tag, aad);

            var totalLen = (uint)(8 + tag.Length + ciphertext.Length);
            var header = new byte[4 + 8 + 16];
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, 4), totalLen);
            BinaryPrimitives.WriteUInt64BigEndian(header.AsSpan(4, 8), _seq);
            Buffer.BlockCopy(tag, 0, header, 12, 16);

            _stream.Write(header, 0, header.Length);
            _stream.Write(ciphertext, 0, ciphertext.Length);
            _stream.Flush();

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Stream] Send failed: {ex.Message}");
            return false;
        }
    }

    private static byte[] BuildTelemetry()
    {
        var telemetry = new byte[44];
        telemetry[0] = 2;

        var fpsX10 = (ushort)(1000.0 / Math.Max(1, MockClientConfiguration.FrameDelayMs) * 10);
        BinaryPrimitives.WriteUInt16BigEndian(telemetry.AsSpan(1, 2), fpsX10);

        telemetry[34] = 0x02;

        BinaryPrimitives.WriteInt16BigEndian(telemetry.AsSpan(35, 2), 2200);
        BinaryPrimitives.WriteUInt16BigEndian(telemetry.AsSpan(37, 2), 5000);
        BinaryPrimitives.WriteInt16BigEndian(telemetry.AsSpan(39, 2), 1110);
        telemetry[41] = 0x07;
        telemetry[42] = 0x00;
        telemetry[43] = 0x00;

        return telemetry;
    }

    private bool IsSessionActive()
    {
        return _aesGcm != null && (_tcpClient?.Connected ?? false);
    }

    private void StartReceiveLoop()
    {
        _receiveCts = new CancellationTokenSource();
        var token = _receiveCts.Token;
        _receiveTask = Task.Run(() => ReceiveLoop(token));
    }

    private void ReceiveLoop(CancellationToken token)
    {
        var header = new byte[4 + 8 + 16];

        try
        {
            while (!token.IsCancellationRequested)
            {
                if (!TryReadExact(header, token))
                {
                    break;
                }

                var totalLen = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(0, 4));
                var seq = BinaryPrimitives.ReadUInt64BigEndian(header.AsSpan(4, 8));

                if (totalLen < 8 + 16 + 1)
                {
                    break;
                }

                var cipherLen = (int)(totalLen - 8 - 16);
                if (cipherLen > _maxCommandCipherBytes)
                {
                    break;
                }

                var tag = header[12..28];
                var cipher = new byte[cipherLen];
                if (!TryReadExact(cipher, token))
                {
                    break;
                }

                if (seq == 0 || seq <= _receiveSeq)
                {
                    continue;
                }

                var iv = new byte[12];
                Buffer.BlockCopy(_downstreamIvBase, 0, iv, 0, 4);
                BinaryPrimitives.WriteUInt64BigEndian(iv.AsSpan(4, 8), seq);

                var aad = new byte[16 + 16 + 8];
                Buffer.BlockCopy(_sessionId, 0, aad, 0, 16);
                Buffer.BlockCopy(_deviceIdRaw, 0, aad, 16, 16);
                BinaryPrimitives.WriteUInt64BigEndian(aad.AsSpan(32, 8), seq);

                var plain = new byte[cipherLen];
                try
                {
                    _downstreamAesGcm!.Decrypt(iv, cipher, tag, plain, aad);
                }
                catch (CryptographicException)
                {
                    Console.WriteLine("[Command] Auth failed, dropping");
                    continue;
                }

                _receiveSeq = seq;

                if (cipherLen >= 2 && plain[0] == _commandVersion)
                {
                    HandleCommand(plain[1], plain.AsSpan(2));
                }
            }
        }
        catch (Exception)
        {
            // stream closed or session ended
        }
    }

    private bool TryReadExact(byte[] buffer, CancellationToken token)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            if (token.IsCancellationRequested)
            {
                return false;
            }

            int read;
            try
            {
                read = _stream!.Read(buffer, offset, buffer.Length - offset);
            }
            catch (IOException)
            {
                return false;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }

            if (read <= 0)
            {
                return false;
            }

            offset += read;
        }

        return true;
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

    private void EndSession()
    {
        _receiveCts?.Cancel();

        _aesGcm?.Dispose();
        _aesGcm = null;

        _downstreamAesGcm?.Dispose();
        _downstreamAesGcm = null;

        _stream?.Close();
        _tcpClient?.Close();
        _stream = null;
        _tcpClient = null;

        _receiveCts?.Dispose();
        _receiveCts = null;
        _receiveTask = null;
    }

    private void WriteAll(byte[] data)
    {
        _stream!.Write(data, 0, data.Length);
        _stream.Flush();
    }

    private byte[] ReadExact(int length)
    {
        var buffer = new byte[length];
        var offset = 0;

        while (offset < length)
        {
            var read = _stream!.Read(buffer, offset, length - offset);
            if (read <= 0)
            {
                throw new IOException("Connection closed during handshake");
            }
            offset += read;
        }

        return buffer;
    }

    private static bool VerifyServerSignature(string serverIdentityPublicKeyBase64, byte[] hash, byte[] signature)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(serverIdentityPublicKeyBase64), out _);

        return ecdsa.VerifyHash(hash, signature, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }

    private static byte[] SignDeviceHello(string privateKeyBase64, byte[] hash)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKeyBase64), out _);

        return ecdsa.SignHash(hash, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }

    private static byte[] ExportUncompressedPublicKey(ECDiffieHellman ecdh)
    {
        var parameters = ecdh.ExportParameters(false);

        var result = new byte[65];
        result[0] = 0x04;
        Buffer.BlockCopy(LeftPad(parameters.Q.X!, 32), 0, result, 1, 32);
        Buffer.BlockCopy(LeftPad(parameters.Q.Y!, 32), 0, result, 33, 32);

        return result;
    }

    private static byte[] DeriveSharedSecret(ECDiffieHellman deviceEcdh, byte[] serverUncompressedPublicKey)
    {
        var serverParameters = new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint
            {
                X = serverUncompressedPublicKey[1..33],
                Y = serverUncompressedPublicKey[33..65]
            }
        };

        using var serverEcdh = ECDiffieHellman.Create(serverParameters);
        return deviceEcdh.DeriveRawSecretAgreement(serverEcdh.PublicKey);
    }

    private static (byte[] ciphertext, byte[] sharedSecret) EncapsulateMlKem(byte[] encapsulationKey)
    {
        var encapsulator = new MLKemEncapsulator(MLKemParameters.ml_kem_768);
        encapsulator.Init(MLKemPublicKeyParameters.FromEncoding(MLKemParameters.ml_kem_768, encapsulationKey));

        var ciphertext = new byte[_mlKemCiphertextLength];
        var sharedSecret = new byte[_mlKemSharedSecretLength];
        encapsulator.Encapsulate(ciphertext, sharedSecret);

        return (ciphertext, sharedSecret);
    }

    private static byte[] DomainWithNullTerminator(string tag)
    {
        var ascii = Encoding.ASCII.GetBytes(tag);
        var result = new byte[ascii.Length + 1];
        Buffer.BlockCopy(ascii, 0, result, 0, ascii.Length);
        return result;
    }

    private static byte[] Concat(params byte[][] arrays)
    {
        var result = new byte[arrays.Sum(array => array.Length)];
        var offset = 0;

        foreach (var array in arrays)
        {
            Buffer.BlockCopy(array, 0, result, offset, array.Length);
            offset += array.Length;
        }

        return result;
    }

    private static byte[] LeftPad(byte[] value, int length)
    {
        if (value.Length == length)
        {
            return value;
        }

        var result = new byte[length];
        Buffer.BlockCopy(value, 0, result, length - value.Length, value.Length);
        return result;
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
