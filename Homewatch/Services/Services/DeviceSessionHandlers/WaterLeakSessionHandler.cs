using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Exceptions;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Threading.Channels;

namespace Homewatch.Core.Services.DeviceSessionHandlers
{
    public class WaterLeakSessionHandler : IDeviceSessionHandler, IWaterLeakCommandDispatcher
    {
        private const int _payloadLength = 18;
        private const int _maxSessionDurationSeconds = 60;
        private const ushort _ropeOpenCircuitKiloohms = 0xFFFF;

        private const double _chargeSenseThresholdToleranceVolts = 0.01;

        private readonly ILogger<WaterLeakSessionHandler> _logger;
        private readonly IWaterLeakDetectorManagerService _waterLeakDetectorManagerService;
        private readonly IWaterLeakDetectorConfigurationRepository _waterLeakDetectorConfigurationRepository;

        private readonly ConcurrentDictionary<Guid, Channel<OutboundDeviceMessageDto>> _commandChannels = new();

        public WaterLeakSessionHandler(ILogger<WaterLeakSessionHandler> logger, IWaterLeakDetectorManagerService waterLeakDetectorManagerService, IWaterLeakDetectorConfigurationRepository waterLeakDetectorConfigurationRepository)
        {
            _logger = logger;
            _waterLeakDetectorManagerService = waterLeakDetectorManagerService;
            _waterLeakDetectorConfigurationRepository = waterLeakDetectorConfigurationRepository;
        }

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.WaterLeak;

        public async Task RunRecieveLoopAsync(ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, CancellationToken cancellationToken)
        {
            using var idleCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            idleCts.CancelAfter(TimeSpan.FromSeconds(_maxSessionDurationSeconds));

            var deviceConfig = await _waterLeakDetectorConfigurationRepository.GetWaterLeakConfigurationAsync(device.Id);

            if (deviceConfig == null)
            {
                _logger.LogCritical("Water leak detector configuration not found. Terminating the connection. DeviceId: {DeviceId}", device.Id);
                return;
            }

            byte[] plaintext;
            try
            {
                plaintext = await secureChannel.ReceiveAsync(idleCts.Token);
            }
            catch (OperationCanceledException)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                _logger.LogWarning("Water Leak {DeviceId}: idle timeout", device.Id);
                return;
            }
            catch (SecureChannelProtocolException ex)
            {
                _logger.LogWarning("Water Leak {DeviceId}: {Reason}", device.Id, ex.Message);
                return;
            }
            catch (CryptographicException ex)
            {
                _logger.LogWarning(ex, "Water Leak {DeviceId}: frame decryption failed", device.Id);
                return;
            }
            catch (EndOfStreamException)
            {
                return;
            }

            if (plaintext.Length < _payloadLength)
            {
                _logger.LogWarning("Water Leak {DeviceId}: frame too small ({Length} bytes)", device.Id, plaintext.Length);
                return;
            }

            var payloadByteArray = plaintext.AsSpan(0, _payloadLength);

            var ropeResistanceKiloohms = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(14, 2));

            var payload = new WaterLeakDetectorPayloadDto
            {
                DeviceId = device.Id,
                LoggedTimeUTC = DateTime.UtcNow,
                PayloadVersion = payloadByteArray[0],
                Event = (WaterLeakEvent)payloadByteArray[1],
                BatteryStateOfChargePercent = payloadByteArray[2] == 0xFF ? double.NaN : payloadByteArray[2],
                BatteryVoltage = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(3, 2)) / 1000.0,
                IsCharging = (payloadByteArray[5] & 0x01) != 0,
                IsLeakActive = (payloadByteArray[5] & 0x02) != 0,
                BootCount = (int)BinaryPrimitives.ReadUInt32BigEndian(payloadByteArray.Slice(6, 4)),
                ChargeSenseVolts = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(10, 2)) / 1000.0,
                ChargeSenseVoltageThreshold = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(12, 2)) / 1000.0,
                RopeResistanceKiloohms = ropeResistanceKiloohms == _ropeOpenCircuitKiloohms ? null : ropeResistanceKiloohms,
                RopeSenseMillivolts = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(16, 2)),
            };

            await _waterLeakDetectorManagerService.IngestAsync(payload, deviceConfig);

            EnqueueOutOfSyncConfig(device.Id, payload, deviceConfig);

            await SendQueuedCommandsAsync(secureChannel, device.Id, cancellationToken);

            if (!DeviceSessionHelper.TryBuildPayload(new OutboundDeviceMessageDto { Command = DeviceCommand.PayloadAck, }, out var responsePayloadBytes))
            {
                _logger.LogError("Could not build water leak detector response payload");
            }

            await secureChannel.SendAsync(responsePayloadBytes, cancellationToken);
        }

        public Task RunSendLoopAsync(ISecureChannel secureChannel, DeviceStreamingHandshakeDto device, CancellationToken cancellationToken)
        {
            return Task.Delay(_maxSessionDurationSeconds * 1000);
        }

        public bool TryEnqueueConfig(Guid deviceId, params List<DeviceEspConfigDto> config)
        {
            return GetOrCreateCommandChannel(deviceId).Writer.TryWrite(new OutboundDeviceMessageDto { Command = DeviceCommand.SaveNewConfig, Config = config });
        }

        private void EnqueueOutOfSyncConfig(Guid deviceId, WaterLeakDetectorPayloadDto payload, WaterLeakConfigurationDto configuration)
        {
            if (Math.Abs(configuration.ChargeSenseVoltageThreshold - payload.ChargeSenseVoltageThreshold) <= _chargeSenseThresholdToleranceVolts)
            {
                return;
            }

            _logger.LogInformation("Stream {DeviceId}: charge sense threshold out of sync, device is running {Reported} V but {Configured} V is configured, queueing a config push",
                deviceId, payload.ChargeSenseVoltageThreshold, configuration.ChargeSenseVoltageThreshold);

            TryEnqueueConfig(deviceId, new DeviceEspConfigDto
            {
                ConfigurationPropertyName = nameof(WaterLeakAvailableConfigsToEdit.ChargeSense),
                Value = configuration.ChargeSenseVoltageThreshold,
            });
        }

        private Channel<OutboundDeviceMessageDto> GetOrCreateCommandChannel(Guid deviceId)
        {
            return _commandChannels.GetOrAdd(deviceId, _ => Channel.CreateBounded<OutboundDeviceMessageDto>(new BoundedChannelOptions(10)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = false,
                SingleWriter = false,
            }));
        }

        private async Task SendQueuedCommandsAsync(ISecureChannel secureChannel, Guid deviceId, CancellationToken cancellationToken)
        {
            var channel = GetOrCreateCommandChannel(deviceId);

            while (channel.Reader.TryRead(out var messageToSend))
            {
                if (!DeviceSessionHelper.TryBuildPayload(messageToSend, out var payload))
                {
                    continue;
                }

                try
                {
                    await secureChannel.SendAsync(payload, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    channel.Writer.TryWrite(messageToSend);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Stream {DeviceId}: failed to send outbound message", deviceId);
                    channel.Writer.TryWrite(messageToSend);
                    return;
                }

                _logger.LogInformation("Stream {DeviceId}: sent command {Command}", deviceId, messageToSend);
            }
        }
    }
}
