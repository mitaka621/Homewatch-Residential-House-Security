using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.LogEventDtos;
using Homewatch.Core.LoggerProviders.DatabaseLogger;
using Microsoft.Extensions.Logging;

namespace Homewatch.Core.Services.SystemServices
{
    public class LogEventService : ILogEventService
    {
        private static readonly TimeSpan _maximumTimestampDifference = TimeSpan.FromMilliseconds(100);

        private readonly ILogMessageRepository _logMessageRepository;
        private readonly ILogEventBroadcaster _logEventBroadcaster;

        public LogEventService(ILogMessageRepository logMessageRepository, ILogEventBroadcaster logEventBroadcaster)
        {
            _logMessageRepository = logMessageRepository;
            _logEventBroadcaster = logEventBroadcaster;
        }

        public async Task<List<LogEventDto>> GetLatestLogEventsAsync(DateTime startUtc, DateTime endUtc, string? category, LogLevel? minimumLogLevel, int maximumCount)
        {
            var storedEvents = await _logMessageRepository.GetLatestLogEventsAsync(startUtc, endUtc, category, minimumLogLevel, maximumCount);

            var eventsNotStoredYet = _logEventBroadcaster.GetRecentDatabaseEvents()
                .Where(x => x.TimestampUtc >= startUtc && x.TimestampUtc <= endUtc)
                .Where(x => category == null || x.Category == category)
                .Where(x => minimumLogLevel == null || x.LogLevel >= minimumLogLevel)
                .Where(x => !storedEvents.Any(y => IsSameEvent(y, x)));

            return storedEvents
                .Concat(eventsNotStoredYet)
                .OrderByDescending(x => x.TimestampUtc)
                .Take(maximumCount)
                .ToList();
        }

        public Task<List<string>> GetCategoriesAsync()
        {
            return _logMessageRepository.GetCategoriesAsync();
        }

        private bool IsSameEvent(LogEventDto storedEvent, LogEventDto recentEvent)
        {
            return (storedEvent.TimestampUtc - recentEvent.TimestampUtc).Duration() <= _maximumTimestampDifference
                && storedEvent.LogLevel == recentEvent.LogLevel
                && storedEvent.Category == LogMessageFieldFormatter.FormatCategory(recentEvent.Category)
                && storedEvent.Message == LogMessageFieldFormatter.FormatMessage(recentEvent.Message);
        }
    }
}
