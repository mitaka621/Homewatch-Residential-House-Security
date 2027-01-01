using MockDeviceConnection.Models;
using MockDeviceConnection.Services;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;
using VentFanMockClient.Enums;

namespace VentFanMockClient.Services;

public class ServerConnection : IDisposable
{
    private const int _maximumAttempts = 3;
    private const int _queuedMessages = 2;

    private readonly TimeSpan _attemptInterval = TimeSpan.FromSeconds(10);
    private readonly TimeSpan _pauseAfterFailedAttempts = TimeSpan.FromSeconds(60);
    private readonly SecureDeviceSession _session;
    private readonly PreprovisionCredentials _credentials;
    private readonly EventLog _eventLog;

    private Channel<byte[]> _receivedMessages = Channel.CreateUnbounded<byte[]>();
    private volatile ConnectionState _state = ConnectionState.Disconnected;
    private int _attempts;

    public ServerConnection(SecureDeviceSession session, PreprovisionCredentials credentials, EventLog eventLog)
    {
        _session = session;
        _credentials = credentials;
        _eventLog = eventLog;

        _session.MessageReceived += OnMessageReceived;
    }

    public ConnectionState State => _state;

    public DateTime NextAttemptAt { get; private set; } = DateTime.UtcNow;

    public bool IsSessionStarted => _state == ConnectionState.Connected;

    public void Maintain()
    {
        if (_session.IsReceiving)
        {
            EndUnansweredSession();
            return;
        }

        if (_state == ConnectionState.WaitingForServer || _state == ConnectionState.Connected)
        {
            _eventLog.Add("The connection to the server ended");
            Disconnect();
        }

        if (DateTime.UtcNow >= NextAttemptAt)
        {
            Connect();
        }
    }

    public bool TryReceive([NotNullWhen(true)] out byte[]? message)
    {
        return _receivedMessages.Reader.TryRead(out message);
    }

    public void ConfirmSession()
    {
        _state = ConnectionState.Connected;
        _attempts = 0;
        NextAttemptAt = DateTime.UtcNow;
    }

    public bool Send(byte[] payload)
    {
        return _session.Send(payload);
    }

    public void Dispose()
    {
        _session.Dispose();
    }

    private void Connect()
    {
        _attempts++;
        _state = ConnectionState.Connecting;
        _eventLog.Add($"Connecting to the server {_credentials.ServerIp}");

        _receivedMessages = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(_queuedMessages)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

        var isSessionOpen = _session.Start(_credentials);
        NextAttemptAt = DateTime.UtcNow + _attemptInterval;

        if (isSessionOpen)
        {
            _state = ConnectionState.WaitingForServer;
            return;
        }

        Disconnect();
    }

    private void EndUnansweredSession()
    {
        if (_state != ConnectionState.WaitingForServer || DateTime.UtcNow < NextAttemptAt)
        {
            return;
        }

        _eventLog.Add("The server did not start the session");
        Disconnect();
    }

    private void Disconnect()
    {
        _session.End();
        _state = ConnectionState.Disconnected;

        if (_attempts >= _maximumAttempts)
        {
            _attempts = 0;
            NextAttemptAt = DateTime.UtcNow + _pauseAfterFailedAttempts;
        }
    }

    private void OnMessageReceived(byte[] message)
    {
        _receivedMessages.Writer.TryWrite(message);
    }
}
