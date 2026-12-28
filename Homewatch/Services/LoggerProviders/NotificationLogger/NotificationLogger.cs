using Homewatch.Infrastructure.Data.Entities;
using Microsoft.Extensions.Logging;

namespace Homewatch.Core.LoggerProviders.NotificationLogger
{
    public sealed class NotificationLogger : ILogger
    {
        private readonly string _category;
        private readonly NotificationLogQueue _queue;

        public NotificationLogger(string category, NotificationLogQueue queue)
        {
            _category = category;
            _queue = queue;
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

            _queue.Enqueue(new LogMessage
            {
                TimestampUTC = DateTime.UtcNow,
                LogLevel = logLevel,
                Category = _category,
                Message = formatter(state, exception),
                Exception = exception?.Message
            });
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            => null;
    }
}
