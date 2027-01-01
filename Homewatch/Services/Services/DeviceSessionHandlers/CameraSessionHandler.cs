using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.TelemetryDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Exceptions;
using Homewatch.Core.Services.Telemetry;
using Homewatch.Core.Utilities;
using MapsterMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Buffers.Binary;
using System.Collections.Concurrent;

namespace Homewatch.Core.Services.DeviceSessionHandlers
{
    public class CameraSessionHandler : IDeviceSessionHandler
    {
        private const int _resolutionHeaderLen = 8;
        private const int _telemetryLengthPrefixLen = 2;
        private const int _telemetryHeaderLen = _resolutionHeaderLen + _telemetryLengthPrefixLen;
        private const int _telemetryPayloadLen = 44;
        private const byte _telemetryVersion = 2;
        private static readonly TimeSpan _telemetrySampleInterval = TimeSpan.FromSeconds(20);

        private readonly ConcurrentDictionary<Guid, CameraSession> _sessions = new();

        private readonly ILogger<CameraSessionHandler> _logger;
        private readonly IActiveCameraConnections _activeCameraConnections;
        private readonly ICameraFramesManagerService _cameraFramesManagerService;
        private readonly ICameraConfigurationRepository _cameraConfigurationRepository;
        private readonly CameraTelemetryQueue _telemetryQueue;
        private readonly ICameraSecurityCoordinator _securityCoordinator;
        private readonly IMapper _mapper;
        private readonly int _sessionExpiryReconnectGracePeriodSeconds;

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.Camera;

        public TimeSpan ReportTimeout { get; }

        public bool SupportsAlarm => true;

        public IReadOnlyList<AutomationEvent> AutomationEvents => [];

        public IReadOnlyList<AutomationActionType> AutomationActions => [];

        public CameraSessionHandler(
            ILogger<CameraSessionHandler> logger,
            IActiveCameraConnections activeCameraConnections,
            ICameraFramesManagerService cameraFramesManagerService,
            CameraTelemetryQueue telemetryQueue,
            ICameraSecurityCoordinator securityCoordinator,
            IConfiguration configuration,
            IMapper mapper,
            ICameraConfigurationRepository cameraConfigurationRepository)
        {
            _logger = logger;
            _activeCameraConnections = activeCameraConnections;
            _cameraFramesManagerService = cameraFramesManagerService;
            _telemetryQueue = telemetryQueue;
            _securityCoordinator = securityCoordinator;
            _mapper = mapper;
            _cameraConfigurationRepository = cameraConfigurationRepository;

            var streamingSection = configuration.GetSection("SecureStreaming");

            ReportTimeout = TimeSpan.FromSeconds(int.Parse(
                streamingSection["FrameReadTimeoutSeconds"]
                ?? throw new ArgumentNullException("Frame read timeout not configured")));

            _sessionExpiryReconnectGracePeriodSeconds = int.Parse(
                streamingSection["SessionExpiryReconnectGracePeriodSeconds"]
                ?? throw new ArgumentNullException("Session expiry reconnect grace period not configured"));
        }

        public async Task OnConnectedAsync(DeviceStreamingHandshakeDto device)
        {
            var session = new CameraSession
            {
                Id = _activeCameraConnections.Register(device.Id),
                Device = _mapper.Map<DeviceStreamingHandshakeWithCameraConfigDto>(device)
            };

            _sessions[device.Id] = session;

            session.Device.CameraConfiguration = await _cameraConfigurationRepository.GetCameraConfigurationAsync(device.Id)
                ?? throw new InvalidOperationException("Camera configuration not found");

            try
            {
                await _securityCoordinator.OnCameraConnectedAsync(device.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Stream {DeviceId}: security coordinator connect hook failed", device.Id);
            }
        }

        public async Task<bool> HandleReportAsync(DeviceStreamingHandshakeDto device, byte[] report)
        {
            var session = _sessions[device.Id];

            if (report.Length < _telemetryHeaderLen)
            {
                throw new SecureChannelProtocolException($"Frame too small ({report.Length} bytes)");
            }

            var telemetryLen = BinaryPrimitives.ReadUInt16BigEndian(report.AsSpan(_resolutionHeaderLen, _telemetryLengthPrefixLen));
            var jpegOffset = _telemetryHeaderLen + telemetryLen;

            if (report.Length < jpegOffset + 1)
            {
                throw new SecureChannelProtocolException($"Frame too small ({report.Length} bytes)");
            }

            var resolutionWidth = (int)BinaryPrimitives.ReadUInt32BigEndian(report.AsSpan(0, 4));
            var resolutionHeight = (int)BinaryPrimitives.ReadUInt32BigEndian(report.AsSpan(4, 4));

            if (!session.IsResolutionChecked)
            {
                session.IsResolutionChecked = true;

                await SyncCameraResolutionWIthServerAsync(session.Device, resolutionWidth, resolutionHeight);
            }

            var now = DateTime.UtcNow;

            var telemetrySample = DecodeTelemetry(report.AsSpan(_telemetryHeaderLen, telemetryLen), device.Id, now);

            if (telemetrySample != null)
            {
                telemetrySample.FrameWidth = resolutionWidth;
                telemetrySample.FrameHeight = resolutionHeight;

                _securityCoordinator.Ingest(telemetrySample);

                if (now - session.LastTelemetrySampleUtc >= _telemetrySampleInterval)
                {
                    _telemetryQueue.Writer.TryWrite(telemetrySample);

                    session.LastTelemetrySampleUtc = now;
                }
            }

            _cameraFramesManagerService.AddFrame(session.Device, report.AsSpan(jpegOffset).ToArray());

            return true;
        }

        public Task OnDisconnectedAsync(DeviceStreamingHandshakeDto device, bool isSessionExpired)
        {
            if (_sessions.TryRemove(device.Id, out var session))
            {
                if (isSessionExpired)
                {
                    _ = DisconnectAfterReconnectGracePeriodAsync(device.Id, session.Id);
                }
                else
                {
                    DisconnectSession(device.Id, session.Id);
                }
            }

            return Task.CompletedTask;
        }

        //an expired session is closed by the server and the camera reconnects right away, so the disconnect waits for the new session to take over the recording
        private async Task DisconnectAfterReconnectGracePeriodAsync(Guid cameraId, Guid sessionId)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_sessionExpiryReconnectGracePeriodSeconds));

                DisconnectSession(cameraId, sessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Stream {DeviceId}: delayed disconnect after session expiry failed", cameraId);
            }
        }

        private void DisconnectSession(Guid cameraId, Guid sessionId)
        {
            _activeCameraConnections.TryRemove(cameraId, sessionId);

            if (!_activeCameraConnections.IsCameraActive(cameraId))
            {
                _securityCoordinator.OnCameraDisconnected(cameraId);
                _cameraFramesManagerService.CloseProcessedFramesCameraChannel(cameraId);
            }
        }

        private async Task SyncCameraResolutionWIthServerAsync(DeviceStreamingHandshakeWithCameraConfigDto deviceWithConfigDto, int width, int height)
        {
            var reportedResolution = CameraSensorResolutionsExtensions.FindBySize(width, height);

            if (reportedResolution == null)
            {
                _logger.LogWarning("Stream {DeviceId}: {Width}x{Height} is not a selectable sensor resolution", deviceWithConfigDto.Id, width, height);
                return;
            }

            if (reportedResolution == deviceWithConfigDto.CameraConfiguration.SensorResolution)
            {
                return;
            }

            try
            {
                deviceWithConfigDto.CameraConfiguration.SensorResolution = await _securityCoordinator.SyncCameraResolutionAsync(deviceWithConfigDto.Id, reportedResolution.Value);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Stream {DeviceId}: camera resolution sync failed", deviceWithConfigDto.Id);
            }
        }

        private CameraTelemetrySampleDto? DecodeTelemetry(ReadOnlySpan<byte> payload, Guid cameraId, DateTime timestampUtc)
        {
            if (payload.Length < _telemetryPayloadLen || payload[0] != _telemetryVersion)
            {
                return null;
            }

            var flags = payload[34];
            var sensorFlags = payload[41];
            var statusFlags = payload[42];
            var eventMask = payload[43];

            return new CameraTelemetrySampleDto
            {
                CameraId = cameraId,
                TimestampUtc = timestampUtc,
                Fps = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(1, 2)) / 10.0,
                AvgCaptureMs = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(3, 2)),
                MaxCaptureMs = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(5, 2)),
                AvgEncryptMs = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(7, 2)),
                MaxEncryptMs = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(9, 2)),
                AvgSendMs = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(11, 2)),
                MaxSendMs = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(13, 2)),
                AvgFrameKB = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(15, 2)),
                MaxFrameKB = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(17, 2)),
                BufferReadyPercent = payload[19],
                FrameCount = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(20, 4)),
                FailedSends = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(24, 4)),
                CaptureFailures = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(28, 4)),
                LightSensorValue = BinaryPrimitives.ReadInt16BigEndian(payload.Slice(32, 2)),
                IsNight = (flags & 0x01) != 0,
                LightSensorPresent = (flags & 0x02) != 0,
                TemperatureC = BinaryPrimitives.ReadInt16BigEndian(payload.Slice(35, 2)) / 100.0,
                HumidityPercent = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(37, 2)) / 100.0,
                DewPointC = BinaryPrimitives.ReadInt16BigEndian(payload.Slice(39, 2)) / 100.0,
                TempHumiditySensorPresent = (sensorFlags & 0x01) != 0,
                MotionSensorPresent = (sensorFlags & 0x02) != 0,
                CaseOpen = (statusFlags & 0x01) != 0,
                MotionActive = (statusFlags & 0x02) != 0,
                MotionEvents = (CameraMotionEvents)eventMask
            };
        }
    }
}
