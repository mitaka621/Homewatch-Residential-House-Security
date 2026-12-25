using Homewatch.Contracts.Dtos.DeviceDtos;

namespace Homewatch.Contracts.Dtos.EnvironmentSensorDtos
{
    public class EnvironmentSensorDto : DeviceDto
    {
        public EnvironmentSensorPayloadDto? LatestTelemetry { get; set; }
    }
}
