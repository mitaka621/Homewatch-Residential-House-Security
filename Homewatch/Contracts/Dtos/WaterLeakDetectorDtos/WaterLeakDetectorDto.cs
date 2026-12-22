using Homewatch.Contracts.Dtos.DeviceDtos;

namespace Homewatch.Contracts.Dtos.WaterLeakDetectorDtos
{
    public class WaterLeakDetectorDto : DeviceDto
    {
        public required WaterLeakShortPayloadDto LatestTelemetry { get; set; }
    }
}
