using Microsoft.Extensions.Logging;

namespace Homewatch.Core.LoggerProviders.WebInterfaceLogger
{
    public sealed class WebInterfaceLoggerProvider : ILoggerProvider
    {
        private readonly LogEventBroadcaster _broadcaster;

        public WebInterfaceLoggerProvider(LogEventBroadcaster broadcaster)
        {
            _broadcaster = broadcaster;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new WebInterfaceLogger(categoryName, _broadcaster);
        }

        public void Dispose()
        {
        }
    }
}
