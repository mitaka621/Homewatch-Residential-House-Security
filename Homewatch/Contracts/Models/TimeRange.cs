namespace Homewatch.Contracts.Models
{
    public record TimeRange(DateTime StartUtc, DateTime EndUtc, bool EndsNow, bool IsCustom, string Name)
    {
        public TimeSpan Duration => EndUtc - StartUtc;

        public static TimeRange CreateLast(TimeSpan duration, string name)
        {
            var endUtc = DateTime.UtcNow;

            return new TimeRange(endUtc - duration, endUtc, EndsNow: true, IsCustom: false, name);
        }

        public TimeRange MoveEndTo(DateTime endUtc)
        {
            return this with
            {
                StartUtc = IsCustom ? StartUtc : StartUtc + (endUtc - EndUtc),
                EndUtc = endUtc
            };
        }
    }
}
