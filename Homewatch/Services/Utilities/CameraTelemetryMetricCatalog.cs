using Homewatch.Contracts.Models;

namespace Homewatch.Core.Utilities
{
    public static class CameraTelemetryMetricCatalog
    {
        private const string _noValue = "-";

        public static CameraTelemetryMetric FramesPerSecond { get; } = new()
        {
            Name = "Frames per second",
            DecimalPlaces = 1,
            GetRealtimeText = x => $"{x.Fps:0.0}",
            GetAverageText = x => $"{x.AvgFps:0.0}",
            GetChartValue = x => x.Fps
        };

        public static IReadOnlyList<CameraTelemetryMetric> Metrics { get; } =
        [
            new()
            {
                Name = "Frame resolution",
                GetRealtimeText = x => x.FrameWidth > 0 && x.FrameHeight > 0 ? $"{x.FrameWidth} x {x.FrameHeight}" : _noValue
            },
            FramesPerSecond,
            new()
            {
                Name = "Capture",
                Unit = "ms",
                GetRealtimeText = x => $"{x.AvgCaptureMs}/{x.MaxCaptureMs}",
                GetAverageText = x => $"{x.AvgCaptureMs:0}",
                GetChartValue = x => x.AvgCaptureMs
            },
            new()
            {
                Name = "Encrypt",
                Unit = "ms",
                GetRealtimeText = x => $"{x.AvgEncryptMs}/{x.MaxEncryptMs}",
                GetAverageText = x => $"{x.AvgEncryptMs:0}",
                GetChartValue = x => x.AvgEncryptMs
            },
            new()
            {
                Name = "Send",
                Unit = "ms",
                GetRealtimeText = x => $"{x.AvgSendMs}/{x.MaxSendMs}",
                GetAverageText = x => $"{x.AvgSendMs:0}",
                GetChartValue = x => x.AvgSendMs
            },
            new()
            {
                Name = "Frame size",
                Unit = "KB",
                GetRealtimeText = x => $"{x.AvgFrameKB}/{x.MaxFrameKB}",
                GetAverageText = x => $"{x.AvgFrameKB:0}",
                GetChartValue = x => x.AvgFrameKB
            },
            new()
            {
                Name = "Buffer ready",
                Unit = "%",
                GetRealtimeText = x => $"{x.BufferReadyPercent}",
                GetAverageText = x => $"{x.AvgBufferReadyPercent:0}",
                GetChartValue = x => x.BufferReadyPercent
            },
            new()
            {
                Name = "Frames sent",
                GetRealtimeText = x => $"{x.FrameCount}",
                GetChartValue = x => x.FrameCount
            },
            new()
            {
                Name = "Failed sends",
                GetRealtimeText = x => $"{x.FailedSends}",
                GetAverageText = x => $"{x.TotalFailedSends}",
                GetChartValue = x => x.FailedSends
            },
            new()
            {
                Name = "Capture failures",
                GetRealtimeText = x => $"{x.CaptureFailures}",
                GetAverageText = x => $"{x.TotalCaptureFailures}",
                GetChartValue = x => x.CaptureFailures
            },
            new()
            {
                Name = "Day / Night",
                GetRealtimeText = x => !x.LightSensorPresent ? _noValue : x.IsNight ? "Night" : "Day"
            },
            new()
            {
                Name = "Light sensor value",
                GetRealtimeText = x => x.LightSensorPresent ? $"{x.LightSensorValue}" : _noValue,
                GetAverageText = x => $"{x.AvgLightSensorValue:0}"
            }
        ];
    }
}
