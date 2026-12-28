using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Dtos.LogEventDtos;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Logging;

namespace Homewatch.Core.LoggerProviders.WebInterfaceLogger
{
    public sealed class WebInterfaceLogger : ILogger
    {
        private readonly string _category;
        private readonly LogEventBroadcaster _broadcaster;

        public WebInterfaceLogger(string category, LogEventBroadcaster broadcaster)
        {
            _category = category;
            _broadcaster = broadcaster;
        }

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            _broadcaster.Publish(new LogEventDto
            {
                TimestampUtc = DateTime.UtcNow,
                LogLevel = logLevel,
                Category = _category,
                Message = formatter(state, exception),
                Exception = exception?.ToString(),
                IsStoredInDatabase = IsStoredInDatabase(logLevel, eventId)
            });
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            => null;

        private bool IsStoredInDatabase(LogLevel logLevel, EventId eventId)
        {
            return eventId != LogEventIds.NotStoredInDatabase
                && logLevel >= LogCategoryUtilities.GetMinimumStoredLogLevel(_category);
        }
    }
}
