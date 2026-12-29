namespace Homewatch.Contracts.Dtos.VentFanDtos
{
    public class VentFanGroupDto
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public double StartTemperatureCelsius { get; set; }

        public double StopTemperatureCelsius { get; set; }

        public bool IsVentilating { get; set; }

        public List<VentFanGroupMemberDto> Fans { get; set; } = [];
    }
}
