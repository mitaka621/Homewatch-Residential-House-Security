using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Exceptions;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;
using System.Text;

namespace Homewatch.Core.Services.DeviceSessionHandlers
{
    public class EnvironmentSensorSessionHandler : IDeviceSessionHandler
    {
        private const int _payloadVersion = 1;
        private const int _payloadLength = 93;
        private const int _reportTimeoutSeconds = 60;
        private const ushort _invalidUnsigned = 0xFFFF;
        private const short _invalidSigned = 0x7FFF;
        private const uint _fanCleaningActiveFlag = 1u << 19;
        private const double _temperatureOffsetTolerance = 0.01;
        private const uint _secondsPerDay = 86400;

        private const EnvironmentSensorFaults _knownFaults = EnvironmentSensorFaults.FanBlocked
            | EnvironmentSensorFaults.Laser
            | EnvironmentSensorFaults.TemperatureAndHumidity
            | EnvironmentSensorFaults.GasSensor
            | EnvironmentSensorFaults.FanSpeed;

        private readonly ILogger<EnvironmentSensorSessionHandler> _logger;
        private readonly IEnvironmentSensorManagerService _environmentSensorManagerService;
        private readonly IEnvironmentSensorConfigurationRepository _environmentSensorConfigurationRepository;
        private readonly IDeviceCommandDispatcher _deviceCommandDispatcher;

        public EnvironmentSensorSessionHandler(
            ILogger<EnvironmentSensorSessionHandler> logger,
            IEnvironmentSensorManagerService environmentSensorManagerService,
            IEnvironmentSensorConfigurationRepository environmentSensorConfigurationRepository,
            IDeviceCommandDispatcher deviceCommandDispatcher)
        {
            _logger = logger;
            _environmentSensorManagerService = environmentSensorManagerService;
            _environmentSensorConfigurationRepository = environmentSensorConfigurationRepository;
            _deviceCommandDispatcher = deviceCommandDispatcher;
        }

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.EnvironmentSensor;

        public TimeSpan ReportTimeout => TimeSpan.FromSeconds(_reportTimeoutSeconds);

        public bool SupportsAlarm => true;

        public IReadOnlyList<AutomationEvent> AutomationEvents => [];

        public IReadOnlyList<AutomationActionType> AutomationActions => [];

        public Task OnConnectedAsync(DeviceStreamingHandshakeDto device)
        {
            return Task.CompletedTask;
        }

        public async Task<bool> HandleReportAsync(DeviceStreamingHandshakeDto device, byte[] report)
        {
            if (report.Length < _payloadLength || report[0] != _payloadVersion)
            {
                throw new SecureChannelProtocolException($"Unsupported frame ({report.Length} bytes)");
            }

            var deviceConfig = await _environmentSensorConfigurationRepository.GetEnvironmentSensorConfigurationAsync(device.Id)
                ?? throw new InvalidOperationException("Environment sensor configuration not found");

            var information = ParseInformation(report);

            await _environmentSensorManagerService.IngestAsync(ParsePayload(device.Id, report), information, deviceConfig);

            EnqueueOutOfSyncConfig(device.Id, information, deviceConfig);

            return true;
        }

        public Task OnDisconnectedAsync(DeviceStreamingHandshakeDto device, bool isSessionExpired)
        {
            return Task.CompletedTask;
        }

        private void EnqueueOutOfSyncConfig(Guid deviceId, EnvironmentSensorInformationDto information, EnvironmentSensorConfigurationDto configuration)
        {
            var fanCleaningIntervalSeconds = (uint)configuration.FanCleaningIntervalDays * _secondsPerDay;

            if (information.FanCleaningIntervalSeconds == fanCleaningIntervalSeconds
                && Math.Abs(information.TemperatureOffsetCelsius - configuration.TemperatureOffsetCelsius) <= _temperatureOffsetTolerance
                && information.AltitudeMeters == configuration.AltitudeMeters
                && information.IsAutomaticSelfCalibrationEnabled == configuration.IsAutomaticSelfCalibrationEnabled)
            {
                return;
            }

            _logger.LogInformation("Environment sensor {DeviceId}: sensor settings out of sync, queueing a config push", deviceId);

            _deviceCommandDispatcher.TryEnqueueConfig(
                deviceId,
                new DeviceEspConfigDto { ConfigurationPropertyName = nameof(EnvironmentSensorAvailableConfigsToEdit.FanCleaningIntervalSeconds), Value = fanCleaningIntervalSeconds },
                new DeviceEspConfigDto { ConfigurationPropertyName = nameof(EnvironmentSensorAvailableConfigsToEdit.TemperatureOffset), Value = configuration.TemperatureOffsetCelsius },
                new DeviceEspConfigDto { ConfigurationPropertyName = nameof(EnvironmentSensorAvailableConfigsToEdit.Altitude), Value = configuration.AltitudeMeters },
                new DeviceEspConfigDto { ConfigurationPropertyName = nameof(EnvironmentSensorAvailableConfigsToEdit.AutomaticSelfCalibration), Value = configuration.IsAutomaticSelfCalibrationEnabled });
        }

        private EnvironmentSensorInformationDto ParseInformation(ReadOnlySpan<byte> payload)
        {
            return new EnvironmentSensorInformationDto
            {
                IsFanCleaningActive = (BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(6, 4)) & _fanCleaningActiveFlag) != 0,
                FanCleaningIntervalSeconds = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(40, 4)),
                TemperatureOffsetCelsius = BinaryPrimitives.ReadInt16BigEndian(payload.Slice(44, 2)) / 100.0,
                AltitudeMeters = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(46, 2)),
                IsAutomaticSelfCalibrationEnabled = payload[48] != 0,
                CarbonDioxideSelfTestResult = (SensorSelfTestResult)payload[49],
                ProductName = ReadText(payload.Slice(50, 8)),
                SerialNumber = ReadText(payload.Slice(58, 24)),
                FirmwareVersion = $"{payload[82]}.{payload[83]}",
                HardwareVersion = $"{payload[84]}.{payload[85]}",
                CarbonDioxideSensorSerialNumber = payload.Slice(87, 6).ContainsAnyExcept((byte)0) ? Convert.ToHexString(payload.Slice(87, 6)) : string.Empty,
            };
        }

        private string ReadText(ReadOnlySpan<byte> field)
        {
            return Encoding.ASCII.GetString(field).TrimEnd('\0');
        }

        private EnvironmentSensorPayloadDto ParsePayload(Guid deviceId, ReadOnlySpan<byte> payload)
        {
            var temperature = BinaryPrimitives.ReadInt16BigEndian(payload.Slice(12, 2));

            return new EnvironmentSensorPayloadDto
            {
                DeviceId = deviceId,
                LoggedTimeUTC = DateTime.UtcNow,
                IsCarbonDioxideSensorAvailable = (payload[1] & 0x01) != 0,
                IsParticleSensorAvailable = (payload[1] & 0x02) != 0,
                IsUsingBackupTemperature = (payload[1] & 0x04) != 0,
                UptimeSeconds = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(2, 4)),
                Faults = (EnvironmentSensorFaults)BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(6, 4)) & _knownFaults,
                CarbonDioxidePartsPerMillion = ReadScaled(payload, 10, 1),
                TemperatureCelsius = temperature == _invalidSigned ? null : temperature / 100.0,
                HumidityPercent = ReadScaled(payload, 14, 100),
                ParticleMassPm1 = ReadScaled(payload, 16, 10),
                ParticleMassPm2p5 = ReadScaled(payload, 18, 10),
                ParticleMassPm4 = ReadScaled(payload, 20, 10),
                ParticleMassPm10 = ReadScaled(payload, 22, 10),
                ParticleCountPm0p5 = ReadScaled(payload, 24, 10),
                ParticleCountPm1 = ReadScaled(payload, 26, 10),
                ParticleCountPm2p5 = ReadScaled(payload, 28, 10),
                ParticleCountPm4 = ReadScaled(payload, 30, 10),
                ParticleCountPm10 = ReadScaled(payload, 32, 10),
                TypicalParticleSizeMicrometers = ReadScaled(payload, 34, 1000),
                VolatileOrganicCompoundIndex = ReadScaled(payload, 36, 10),
                NitrogenOxideIndex = ReadScaled(payload, 38, 10),
            };
        }

        private double? ReadScaled(ReadOnlySpan<byte> payload, int offset, double scale)
        {
            var value = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(offset, 2));

            return value == _invalidUnsigned ? null : value / scale;
        }
    }
}
