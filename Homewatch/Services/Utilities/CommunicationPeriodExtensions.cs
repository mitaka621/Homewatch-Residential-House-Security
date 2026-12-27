using Homewatch.Contracts.Enums;

namespace Homewatch.Core.Utilities
{
    public static class CommunicationPeriodExtensions
    {
        public static TimeSpan? ToTimeSpan(this CommunicationPeriod communicationPeriod)
        {
            return communicationPeriod switch
            {
                CommunicationPeriod.OneMinute => TimeSpan.FromMinutes(1),
                CommunicationPeriod.FiveMinutes => TimeSpan.FromMinutes(5),
                CommunicationPeriod.FifteenMinutes => TimeSpan.FromMinutes(15),
                CommunicationPeriod.ThirtyMinutes => TimeSpan.FromMinutes(30),
                CommunicationPeriod.OneHour => TimeSpan.FromHours(1),
                CommunicationPeriod.SixHours => TimeSpan.FromHours(6),
                CommunicationPeriod.TwelveHours => TimeSpan.FromHours(12),
                CommunicationPeriod.OneDay => TimeSpan.FromDays(1),
                CommunicationPeriod.TwoDays => TimeSpan.FromDays(2),
                CommunicationPeriod.ThreeDays => TimeSpan.FromDays(3),
                CommunicationPeriod.OneWeek => TimeSpan.FromDays(7),
                _ => null
            };
        }
    }
}
