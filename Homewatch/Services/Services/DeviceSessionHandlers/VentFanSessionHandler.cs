using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.VentFanDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Exceptions;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;

namespace Homewatch.Core.Services.DeviceSessionHandlers
{
    public class VentFanSessionHandler : IDeviceSessionHandler
    {
        private const int _payloadVersion = 1;
        private const int _payloadLength = 11;
        private const int _reportTimeoutSeconds = 60;
        private const short _invalidTemperature = short.MinValue;
        private const byte _fanRunningFlag = 0x01;
        private const byte _localControlFlag = 0x02;
        private const byte _limitSwitchFlag = 0x04;
        private const byte _alarmSoundingFlag = 0x08;
        private const byte _doorPositionAbnormalFlag = 0x10;
        private const byte _fanJammedFlag = 0x20;

        private readonly ILogger<VentFanSessionHandler> _logger;
        private readonly IVentFanManagerService _ventFanManagerService;
        private readonly IVentFanGroupControlService _ventFanGroupControlService;

        public VentFanSessionHandler(
            ILogger<VentFanSessionHandler> logger,
            IVentFanManagerService ventFanManagerService,
            IVentFanGroupControlService ventFanGroupControlService)
        {
            _logger = logger;
            _ventFanManagerService = ventFanManagerService;
            _ventFanGroupControlService = ventFanGroupControlService;
        }

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.VentFan;

        public TimeSpan ReportTimeout => TimeSpan.FromSeconds(_reportTimeoutSeconds);

        public bool SupportsAlarm => true;

        public IReadOnlyList<AutomationEvent> AutomationEvents => [];

        public IReadOnlyList<AutomationActionType> AutomationActions => [];

        public async Task OnConnectedAsync(DeviceStreamingHandshakeDto device)
        {
            await _ventFanGroupControlService.SyncRunningStateAsync(device.Id);
        }

        public async Task<bool> HandleReportAsync(DeviceStreamingHandshakeDto device, byte[] report)
        {
            if (report.Length < _payloadLength || report[0] != _payloadVersion)
            {
                throw new SecureChannelProtocolException($"Unsupported frame ({report.Length} bytes)");
            }

            var payload = ParsePayload(device.Id, report);

            await _ventFanManagerService.IngestAsync(payload);

            try
            {
                await _ventFanGroupControlService.HandleReportAsync(payload);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Vent fan group control failed for device {DeviceId}", payload.DeviceId);
            }

            return true;
        }

        public Task OnDisconnectedAsync(DeviceStreamingHandshakeDto device, bool isSessionExpired)
        {
            return Task.CompletedTask;
        }

        private VentFanPayloadDto ParsePayload(Guid deviceId, ReadOnlySpan<byte> payload)
        {
            var doorState = (VentDoorState)payload[1];
            var temperature = BinaryPrimitives.ReadInt16BigEndian(payload.Slice(2, 2));
            var flags = payload[6];

            return new VentFanPayloadDto
            {
                DeviceId = deviceId,
                LoggedTimeUTC = DateTime.UtcNow,
                DoorState = Enum.IsDefined(doorState) ? doorState : VentDoorState.Unknown,
                TemperatureCelsius = temperature == _invalidTemperature ? null : temperature / 100.0,
                FanRevolutionsPerMinute = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(4, 2)),
                IsFanRunning = (flags & _fanRunningFlag) != 0,
                IsControlledLocally = (flags & _localControlFlag) != 0,
                IsLimitSwitchEngaged = (flags & _limitSwitchFlag) != 0,
                IsAlarmSounding = (flags & _alarmSoundingFlag) != 0,
                IsDoorPositionAbnormal = (flags & _doorPositionAbnormalFlag) != 0,
                IsFanJammed = (flags & _fanJammedFlag) != 0,
                UptimeSeconds = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(7, 4))
            };
        }
    }
}
