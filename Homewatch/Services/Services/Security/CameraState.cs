using Homewatch.Contracts.Dtos.TelemetryDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Core.Services.Security
{
    internal sealed class CameraState
    {
        public readonly object Sync = new();

        public bool Connected;
        public bool Armed;
        public bool CaseSensorInstalled = true;
        public double MovementThresholdOffset;
        public double RotationThresholdOffset;
        public CameraSensorResolutions SensorResolution = CameraSensorResolutions.Resolution2048x1536;
        public bool IsSensorResolutionChangePending;
        public bool HasReportedTamper;
        public bool AwaitingClear;
        public DateTime AwaitingClearUntil;
        public bool Warning;
        public string? WarningReason;
        public DateTime SuppressTamperUntil;
        public DateTime LastNotifyUtc;
        public CameraTelemetrySampleDto? Latest;
    }
}
