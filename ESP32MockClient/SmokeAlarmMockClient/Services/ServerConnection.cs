using MockDeviceConnection.Models;
using MockDeviceConnection.Services;
using SmokeAlarmMockClient.Configuration;
using SmokeAlarmMockClient.Enums;
using SmokeAlarmMockClient.Models;
using System.Threading.Channels;

namespace SmokeAlarmMockClient.Services;

public class ServerConnection : IDisposable
{
    private const int _maximumAttempts = 3;
    private const byte _messageVersion = 1;
    private const int _messageHeaderLength = 2;

    private readonly TimeSpan _acknowledgementTimeout = TimeSpan.FromSeconds(5);
    private readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(10);
    private readonly SecureDeviceSession _session;
    private readonly PreprovisionCredentials _credentials;
    private readonly DetectorConfiguration _configuration;
    private readonly EventLog _eventLog;

    private Channel<byte[]> _receivedMessages = Channel.CreateUnbounded<byte[]>();
    private volatile LogEntry? _lastServerCommand;

    public ServerConnection(
        SecureDeviceSession session,
        PreprovisionCredentials credentials,
        DetectorConfiguration configuration,
        EventLog eventLog)
    {
        _session = session;
        _credentials = credentials;
        _configuration = configuration;
        _eventLog = eventLog;

        _session.MessageReceived += OnMessageReceived;
    }

    public LogEntry? LastServerCommand => _lastServerCommand;

    public async Task<DeliveryResult> DeliverAsync(SmokeAlarmReport report, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= _maximumAttempts; attempt++)
        {
            var result = await TryDeliverAsync(report, cancellationToken);
            _session.End();

            if (result != DeliveryResult.Failed)
            {
                return result;
            }

            if (attempt < _maximumAttempts)
            {
                _eventLog.Add($"The report was not delivered, next attempt in {_retryDelay.TotalSeconds:0} seconds");
                await Task.Delay(_retryDelay, cancellationToken);
            }
        }

        _eventLog.Add($"The report was not delivered after {_maximumAttempts} attempts");

        return DeliveryResult.Failed;
    }

    public void Dispose()
    {
        _session.Dispose();
    }

    private async Task<DeliveryResult> TryDeliverAsync(SmokeAlarmReport report, CancellationToken cancellationToken)
    {
        _receivedMessages = Channel.CreateUnbounded<byte[]>();

        if (!_session.Start(_credentials) || !_session.Send(report.Serialize()))
        {
            return DeliveryResult.Failed;
        }

        _eventLog.Add($"Report sent: {report}");

        return await WaitForAcknowledgementAsync(cancellationToken);
    }

    private async Task<DeliveryResult> WaitForAcknowledgementAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_acknowledgementTimeout);

        try
        {
            while (true)
            {
                var result = HandleMessage(await _receivedMessages.Reader.ReadAsync(timeout.Token));

                if (result != null)
                {
                    return result.Value;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _eventLog.Add("The server did not confirm the report");

            return DeliveryResult.Failed;
        }
    }

    private DeliveryResult? HandleMessage(byte[] message)
    {
        if (message.Length < _messageHeaderLength || message[0] != _messageVersion)
        {
            RememberServerCommand("Unsupported message");
            return null;
        }

        switch ((DeviceCommand)message[1])
        {
            case DeviceCommand.AcknowledgeReport:
                _eventLog.Add("The server confirmed the report");
                return DeliveryResult.Acknowledged;
            case DeviceCommand.SaveNewConfiguration when _configuration.TryApply(message[_messageHeaderLength..]):
                RememberServerCommand($"Detect the charger from {_configuration.ChargeSenseThresholdVolts} volts");
                return DeliveryResult.ConfigurationChanged;
            default:
                RememberServerCommand($"Ignored command {message[1]}");
                return null;
        }
    }

    private void RememberServerCommand(string text)
    {
        _lastServerCommand = new LogEntry(DateTime.Now, text);
        _eventLog.Add($"Command from the server: {text}");
    }

    private void OnMessageReceived(byte[] message)
    {
        _receivedMessages.Writer.TryWrite(message);
    }
}
