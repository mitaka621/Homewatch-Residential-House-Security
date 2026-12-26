namespace Homewatch.Contracts.Dtos.DeviceDtos
{
    public class BatteryReadingDto
    {
        public DateTime LoggedTimeUTC { get; set; }

        public double StateOfChargePercent { get; set; }

        public double Voltage { get; set; }
    }
}
