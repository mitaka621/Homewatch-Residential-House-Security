namespace Homewatch.Contracts.Dtos.VideoChunkDtos
{
    public class RecordedVideoHourDto
    {
        public Guid DeviceId { get; set; }

        public DateTime StartUtc { get; set; }

        public double SizeInMB { get; set; }
    }
}
