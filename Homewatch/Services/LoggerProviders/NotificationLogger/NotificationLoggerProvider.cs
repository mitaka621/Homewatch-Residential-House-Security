using Microsoft.Extensions.Logging;

namespace Homewatch.Core.LoggerProviders.NotificationLogger
{
    public sealed class NotificationLoggerProvider : ILoggerProvider
    {
        private readonly NotificationLogQueue _queue;

        public NotificationLoggerProvider(NotificationLogQueue queue)
        {
            _queue = queue;
        }

        public ILogger CreateLogger(string categoryName)
            => new NotificationLogger(categoryName, _queue);

        public void Dispose()
        {
        }
    }
}
