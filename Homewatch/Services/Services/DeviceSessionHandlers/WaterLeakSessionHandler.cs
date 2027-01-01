using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Exceptions;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;

namespace Homewatch.Core.Services.DeviceSessionHandlers
{
    public class WaterLeakSessionHandler : IDeviceSessionHandler
    {
        private const int _payloadLength = 18;
        private const int _reportTimeoutSeconds = 60;
        private const ushort _ropeOpenCircuitKiloohms = 0xFFFF;

        //the device stores the threshold with two decimals
        private const double _chargeSenseThresholdToleranceVolts = 0.006;

        private readonly ILogger<WaterLeakSessionHandler> _logger;
        private readonly IWaterLeakDetectorManagerService _waterLeakDetectorManagerService;
        private readonly IWaterLeakDetectorConfigurationRepository _waterLeakDetectorConfigurationRepository;
        private readonly IDeviceCommandDispatcher _deviceCommandDispatcher;

        public WaterLeakSessionHandler(ILogger<WaterLeakSessionHandler> logger, IWaterLeakDetectorManagerService waterLeakDetectorManagerService, IWaterLeakDetectorConfigurationRepository waterLeakDetectorConfigurationRepository, IDeviceCommandDispatcher deviceCommandDispatcher)
        {
            _logger = logger;
            _waterLeakDetectorManagerService = waterLeakDetectorManagerService;
            _waterLeakDetectorConfigurationRepository = waterLeakDetectorConfigurationRepository;
            _deviceCommandDispatcher = deviceCommandDispatcher;
        }

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.WaterLeak;

        public TimeSpan ReportTimeout => TimeSpan.FromSeconds(_reportTimeoutSeconds);

        public bool SupportsAlarm => false;

        public IReadOnlyList<AutomationEvent> AutomationEvents => [];

        public IReadOnlyList<AutomationActionType> AutomationActions => [];

        public Task OnConnectedAsync(DeviceStreamingHandshakeDto device)
        {
            return Task.CompletedTask;
        }

        public async Task<bool> HandleReportAsync(DeviceStreamingHandshakeDto device, byte[] report)
        {
            if (report.Length < _payloadLength)
            {
                throw new SecureChannelProtocolException($"Frame too small ({report.Length} bytes)");
            }

            var deviceConfig = await _waterLeakDetectorConfigurationRepository.GetWaterLeakConfigurationAsync(device.Id)
                ?? throw new InvalidOperationException("Water leak detector configuration not found");

            var payloadByteArray = report.AsSpan(0, _payloadLength);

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

            _deviceCommandDispatcher.TryEnqueueAcknowledgement(device.Id);

            return false;
        }

        public Task OnDisconnectedAsync(DeviceStreamingHandshakeDto device, bool isSessionExpired)
        {
            return Task.CompletedTask;
        }

        private void EnqueueOutOfSyncConfig(Guid deviceId, WaterLeakDetectorPayloadDto payload, WaterLeakConfigurationDto configuration)
        {
            if (Math.Abs(configuration.ChargeSenseVoltageThreshold - payload.ChargeSenseVoltageThreshold) <= _chargeSenseThresholdToleranceVolts)
            {
                return;
            }

            _logger.LogInformation("Stream {DeviceId}: charge sense threshold out of sync, device is running {Reported} V but {Configured} V is configured, queueing a config push",
                deviceId, payload.ChargeSenseVoltageThreshold, configuration.ChargeSenseVoltageThreshold);

            _deviceCommandDispatcher.TryEnqueueConfig(deviceId, new DeviceEspConfigDto
            {
                ConfigurationPropertyName = nameof(WaterLeakAvailableConfigsToEdit.ChargeSense),
                Value = configuration.ChargeSenseVoltageThreshold,
            });
        }
    }
}
