using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.VentFanDtos
{
    public class VentFanDto : DeviceDto
    {
        public VentFanType FanType { get; set; }

        public VentFanPayloadDto? LatestTelemetry { get; set; }
    }
}
