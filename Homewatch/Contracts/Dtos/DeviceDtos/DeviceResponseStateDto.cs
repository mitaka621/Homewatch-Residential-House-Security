namespace Homewatch.Contracts.Dtos.DeviceDtos
{
    public class DeviceResponseStateDto
    {
        public Guid Id { get; set; }

        public string? Name { get; set; }

        public DateTime LastChangedAt { get; set; }
    }
}
