using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Exceptions;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceSessionRunner : IDeviceSessionRunner
    {
        private static readonly TimeSpan _closeTimeout = TimeSpan.FromSeconds(10);

        private readonly ILogger<DeviceSessionRunner> _logger;
        private readonly ActiveDeviceConnections _activeDeviceConnections;
        private readonly IAlarmService _alarmService;
        private readonly TimeSpan _maxSessionDuration;
        private readonly long _maxSessionReports;

        public DeviceSessionRunner(
            ILogger<DeviceSessionRunner> logger,
            ActiveDeviceConnections activeDeviceConnections,
            IAlarmService alarmService,
            IConfiguration configuration)
        {
            _logger = logger;
            _activeDeviceConnections = activeDeviceConnections;
            _alarmService = alarmService;

            var streamingSection = configuration.GetSection("SecureStreaming");

            _maxSessionDuration = TimeSpan.FromMinutes(int.Parse(
                streamingSection["MaxSessionDurationMinutes"]
                ?? throw new ArgumentNullException("Max session duration not configured")));

            _maxSessionReports = long.Parse(
                streamingSection["MaxSessionFrames"]
                ?? throw new ArgumentNullException("Max session frames not configured"));
        }

        public async Task RunAsync(IDeviceSessionHandler handler, ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, CancellationToken cancellationToken)
        {
            var connection = _activeDeviceConnections.Open(device.Id, handler.SupportsAlarm);
            var isSessionExpired = false;

            try
            {
                await connection.PreviousConnectionClosed;

                await handler.OnConnectedAsync(device);

                if (handler.SupportsAlarm)
                {
                    _alarmService.SendCurrentState(device.Id);
                }

                isSessionExpired = await ExchangeMessagesAsync(handler, secureChannel, device, connection, cancellationToken);
            }
            catch (SecureChannelProtocolException ex)
            {
                _logger.LogWarning("{DeviceCategory} {DeviceId}: {Reason}", device.DeviceCategory, device.Id, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{DeviceCategory} {DeviceId}: session failed", device.DeviceCategory, device.Id);
            }
            finally
            {
                await CloseAsync(handler, device, connection, isSessionExpired);
            }
        }

        private async Task<bool> ExchangeMessagesAsync(IDeviceSessionHandler handler, ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, DeviceConnection connection, CancellationToken cancellationToken)
        {
            using var receiveCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, connection.DisconnectToken);
            using var sendCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            var sendLoop = SendCommandsAsync(secureChannel, device, connection, sendCancellation.Token);

            try
            {
                return await ReceiveReportsAsync(handler, secureChannel, device, connection, receiveCancellation.Token);
            }
            finally
            {
                connection.CompleteCommands();
                sendCancellation.CancelAfter(_closeTimeout);

                await sendLoop;
            }
        }

        private async Task<bool> ReceiveReportsAsync(IDeviceSessionHandler handler, ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, DeviceConnection connection, CancellationToken cancellationToken)
        {
            var sessionExpiresAt = DateTime.UtcNow + _maxSessionDuration;
            long receivedReports = 0;

            while (DateTime.UtcNow < sessionExpiresAt && receivedReports < _maxSessionReports)
            {
                var report = await ReceiveReportAsync(secureChannel, device, handler.ReportTimeout, cancellationToken);

                if (report == null)
                {
                    return false;
                }

                receivedReports++;

                if (!await handler.HandleReportAsync(device, report))
                {
                    connection.CompleteCommands();

                    //the device can lose the last commands if the server closes the connection first
                    await ReceiveReportAsync(secureChannel, device, _closeTimeout, cancellationToken);

                    return false;
                }
            }

            _logger.LogInformation("{DeviceCategory} {DeviceId}: session expired", device.DeviceCategory, device.Id);

            return true;
        }

        private async Task<byte[]?> ReceiveReportAsync(ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, TimeSpan timeout, CancellationToken cancellationToken)
        {
            using var idleCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            idleCancellation.CancelAfter(timeout);

            try
            {
                return await secureChannel.ReceiveAsync(idleCancellation.Token);
            }
            catch (OperationCanceledException)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning("{DeviceCategory} {DeviceId}: idle timeout", device.DeviceCategory, device.Id);
                }
            }
            catch (SecureChannelProtocolException ex)
            {
                _logger.LogWarning("{DeviceCategory} {DeviceId}: {Reason}", device.DeviceCategory, device.Id, ex.Message);
            }
            catch (CryptographicException ex)
            {
                _logger.LogWarning(ex, "{DeviceCategory} {DeviceId}: frame decryption failed", device.DeviceCategory, device.Id);
            }
            catch (IOException)
            {
            }

            return null;
        }

        private async Task SendCommandsAsync(ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, DeviceConnection connection, CancellationToken cancellationToken)
        {
            try
            {
                await foreach (var message in connection.Commands.ReadAllAsync(cancellationToken))
                {
                    if (!DeviceSessionHelper.TryBuildPayload(message, out var payload))
                    {
                        continue;
                    }

                    await secureChannel.SendAsync(payload, cancellationToken);

                    _logger.LogInformation(
                        "{DeviceCategory} {DeviceId}: sent command {Command} {DeviceSpecificCommand}",
                        device.DeviceCategory,
                        device.Id,
                        message.Command,
                        message.DeviceSpecificCommand);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "{DeviceCategory} {DeviceId}: failed to send a command", device.DeviceCategory, device.Id);

                connection.Disconnect();
            }
        }

        private async Task CloseAsync(IDeviceSessionHandler handler, DeviceStreamingHandshakeDto device, DeviceConnection connection, bool isSessionExpired)
        {
            connection.CompleteCommands();

            try
            {
                if (!_activeDeviceConnections.IsReplaced(connection))
                {
                    await handler.OnDisconnectedAsync(device, isSessionExpired);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{DeviceCategory} {DeviceId}: disconnect failed", device.DeviceCategory, device.Id);
            }
            finally
            {
                _activeDeviceConnections.Close(connection);
            }
        }
    }
}
