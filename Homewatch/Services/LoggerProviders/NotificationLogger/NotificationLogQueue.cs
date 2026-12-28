using Homewatch.Infrastructure.Data.Entities;
using System.Threading.Channels;

namespace Homewatch.Core.LoggerProviders.NotificationLogger
{
    public sealed class NotificationLogQueue
    {
        private readonly Channel<LogMessage> _channel = Channel.CreateBounded<LogMessage>(
            new BoundedChannelOptions(1_000) { FullMode = BoundedChannelFullMode.DropOldest });

        public ChannelReader<LogMessage> Reader => _channel.Reader;

        public void Enqueue(LogMessage logMessage)
        {
            _channel.Writer.TryWrite(logMessage);
        }
    }
}
