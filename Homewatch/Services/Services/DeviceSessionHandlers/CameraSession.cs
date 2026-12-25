using Homewatch.Contracts.Dtos.DeviceDtos;

namespace Homewatch.Core.Services.DeviceSessionHandlers
{
    internal sealed class CameraSession
    {
        public required Guid Id { get; init; }

        public required DeviceStreamingHandshakeWithCameraConfigDto Device { get; init; }

        public bool IsResolutionChecked { get; set; }

        public DateTime LastTelemetrySampleUtc { get; set; } = DateTime.MinValue;
    }
}
