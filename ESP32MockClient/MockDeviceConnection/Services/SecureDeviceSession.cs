using MockDeviceConnection.Models;
using Org.BouncyCastle.Crypto.Kems;
using Org.BouncyCastle.Crypto.Parameters;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace MockDeviceConnection.Services;

public class SecureDeviceSession : IDisposable
{
    private const string _streamDomainTag = "CAMPR-STREAM-V2";
    private const string _streamHkdfInfo = "CAMPR-STREAM-V2-derived";
    private const int _handshakeTimeoutMs = 10000;
    private const int _mlKemEncapsulationKeyLength = 1184;
    private const int _mlKemCiphertextLength = 1088;
    private const int _mlKemSharedSecretLength = 32;
    private const int _serverHelloLength = 32 + 65 + _mlKemEncapsulationKeyLength + 64;
    private const int _maxMessageCipherBytes = 4096;

    private readonly int _serverTcpPort;
    private readonly Action<string> _log;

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

    public SecureDeviceSession(int serverTcpPort, Action<string> log)
    {
        _serverTcpPort = serverTcpPort;
        _log = log;
    }

    public event Action<byte[]>? MessageReceived;

    public bool IsActive => _aesGcm != null && (_tcpClient?.Connected ?? false);

    public bool IsReceiving => _receiveTask is { IsCompleted: false };

    public bool Start(PreprovisionCredentials credentials)
    {
        try
        {
            _tcpClient = new TcpClient { NoDelay = true };
            _tcpClient.Connect(credentials.ServerIp, _serverTcpPort);
            _stream = _tcpClient.GetStream();
            _stream.ReadTimeout = _handshakeTimeoutMs;

            if (!PerformHandshake(credentials))
            {
                _log("[Stream] Handshake failed");
                return false;
            }

            _stream.ReadTimeout = Timeout.Infinite;
            StartReceiveLoop();

            _log("[Stream] Secure session established");
            return true;
        }
        catch (Exception ex)
        {
            _log($"[Stream] Connection failed: {ex.Message}");
            return false;
        }
    }

    public bool Send(byte[] plaintext)
    {
        if (_stream == null || _aesGcm == null)
        {
            return false;
        }

        try
        {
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
            _log($"[Stream] Send failed: {ex.Message}");
            return false;
        }
    }

    public void End()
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

    public void Dispose()
    {
        End();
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
            _log("[Stream] Server ephemeral public key format invalid");
            return false;
        }

        var domain = DomainWithNullTerminator(_streamDomainTag);

        var serverSignatureHash = SHA256.HashData(
            Concat(domain, _deviceIdRaw, nonceServer, ephemeralServerPub, mlKemEncapsulationKey));
        if (!VerifyServerSignature(credentials.ServerIdentityPublicKey, serverSignatureHash, serverSignature))
        {
            _log("[Stream] Server signature INVALID");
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
                if (cipherLen > _maxMessageCipherBytes)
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
                    _log("[Command] Auth failed, dropping");
                    continue;
                }

                _receiveSeq = seq;

                MessageReceived?.Invoke(plain);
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
}
