using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Exceptions;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;

namespace Homewatch.Core.Services.DeviceSessionHandlers
{
    public class SmokeAlarmSessionHandler : IDeviceSessionHandler
    {
        private const int _payloadLength = 15;
        private const int _reportTimeoutSeconds = 60;

        //the device stores the threshold with two decimals
        private const double _chargeSenseThresholdToleranceVolts = 0.006;

        private readonly ILogger<SmokeAlarmSessionHandler> _logger;
        private readonly ISmokeAlarmDetectorManagerService _smokeAlarmDetectorManagerService;
        private readonly ISmokeAlarmDetectorConfigurationRepository _smokeAlarmDetectorConfigurationRepository;
        private readonly IDeviceCommandDispatcher _deviceCommandDispatcher;

        public SmokeAlarmSessionHandler(ILogger<SmokeAlarmSessionHandler> logger, ISmokeAlarmDetectorManagerService smokeAlarmDetectorManagerService, ISmokeAlarmDetectorConfigurationRepository smokeAlarmDetectorConfigurationRepository, IDeviceCommandDispatcher deviceCommandDispatcher)
        {
            _logger = logger;
            _smokeAlarmDetectorManagerService = smokeAlarmDetectorManagerService;
            _smokeAlarmDetectorConfigurationRepository = smokeAlarmDetectorConfigurationRepository;
            _deviceCommandDispatcher = deviceCommandDispatcher;
        }

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.SmokeAlarm;

        public TimeSpan ReportTimeout => TimeSpan.FromSeconds(_reportTimeoutSeconds);

        public bool SupportsAlarm => false;

        public IReadOnlyList<AutomationEvent> AutomationEvents { get; } = [AutomationEvent.FireDetected, AutomationEvent.FireCleared];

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

            var deviceConfig = await _smokeAlarmDetectorConfigurationRepository.GetSmokeAlarmConfigurationAsync(device.Id)
                ?? throw new InvalidOperationException("Smoke alarm configuration not found");

            var payloadByteArray = report.AsSpan(0, _payloadLength);

            var payload = new SmokeAlarmDetectorPayloadDto
            {
                DeviceId = device.Id,
                LoggedTimeUTC = DateTime.UtcNow,
                PayloadVersion = payloadByteArray[0],
                Event = (SmokeAlarmEvent)payloadByteArray[1],
                BatterySOCPercent = payloadByteArray[2] == 0xFF ? double.NaN : payloadByteArray[2],
                BatteryVoltage = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(3, 2)) / 1000.0,
                IsCharging = (payloadByteArray[5] & 0x01) != 0,
                BootCount = (int)BinaryPrimitives.ReadUInt32BigEndian(payloadByteArray.Slice(6, 4)),
                DetectedAlarmBeepCount = payloadByteArray[10],
                ChargingSenseVolts = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(11, 2)) / 1000.0,
                ChargeSenseVoltageThreashold = BinaryPrimitives.ReadUInt16BigEndian(payloadByteArray.Slice(13, 2)) / 1000.0,
            };

            await _smokeAlarmDetectorManagerService.IngestAsync(payload, deviceConfig);

            EnqueueOutOfSyncConfig(device.Id, payload, deviceConfig);

            _deviceCommandDispatcher.TryEnqueueAcknowledgement(device.Id);

            return false;
        }

        public Task OnDisconnectedAsync(DeviceStreamingHandshakeDto device, bool isSessionExpired)
        {
            return Task.CompletedTask;
        }

        private void EnqueueOutOfSyncConfig(Guid deviceId, SmokeAlarmDetectorPayloadDto payload, SmokeAlarmConfigurationDto configuration)
        {
            if (Math.Abs(configuration.ChargeSenseVoltageThreashold - payload.ChargeSenseVoltageThreashold) <= _chargeSenseThresholdToleranceVolts)
            {
                return;
            }

            _logger.LogInformation("Stream {DeviceId}: charge sense threshold out of sync, device is running {Reported} V but {Configured} V is configured, queueing a config push",
                deviceId, payload.ChargeSenseVoltageThreashold, configuration.ChargeSenseVoltageThreashold);

            _deviceCommandDispatcher.TryEnqueueConfig(deviceId, new DeviceEspConfigDto
            {
                ConfigurationPropertyName = nameof(SmokeAlarmAvailibleConfigsToEdit.ChargeSense),
                Value = configuration.ChargeSenseVoltageThreashold,
            });
        }
    }
}
