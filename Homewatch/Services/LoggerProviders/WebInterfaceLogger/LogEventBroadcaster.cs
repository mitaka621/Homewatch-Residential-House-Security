using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.LogEventDtos;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Homewatch.Core.LoggerProviders.WebInterfaceLogger
{
    public sealed class LogEventBroadcaster : ILogEventBroadcaster
    {
        private const int _subscriberCapacity = 1000;
        private const int _recentEventCapacity = 200;
        private static readonly TimeSpan _batchInterval = TimeSpan.FromMilliseconds(250);

        private readonly object _lock = new();
        private readonly List<Channel<LogEventDto>> _subscribers = new();
        private readonly Queue<LogEventDto> _recentEvents = new();
        private readonly Queue<LogEventDto> _recentDatabaseEvents = new();

        public DateTime StartedUtc { get; } = DateTime.UtcNow;

        public void Publish(LogEventDto logEvent)
        {
            lock (_lock)
            {
                AddRecentEvent(_recentEvents, logEvent);

                if (logEvent.IsStoredInDatabase)
                {
                    AddRecentEvent(_recentDatabaseEvents, logEvent);
                }

                foreach (var subscriber in _subscribers)
                {
                    subscriber.Writer.TryWrite(logEvent);
                }
            }
        }

        public List<LogEventDto> GetRecentDatabaseEvents()
        {
            lock (_lock)
            {
                return _recentDatabaseEvents.ToList();
            }
        }

        public async IAsyncEnumerable<List<LogEventDto>> SubscribeAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var subscriber = Channel.CreateBounded<LogEventDto>(
                new BoundedChannelOptions(_subscriberCapacity) { FullMode = BoundedChannelFullMode.DropOldest });

            List<LogEventDto> recentEvents;

            lock (_lock)
            {
                recentEvents = _recentEvents.ToList();
                _subscribers.Add(subscriber);
            }

            try
            {
                yield return recentEvents;

                while (await subscriber.Reader.WaitToReadAsync(cancellationToken))
                {
                    var batch = new List<LogEventDto>();

                    while (batch.Count < _subscriberCapacity && subscriber.Reader.TryRead(out var logEvent))
                    {
                        batch.Add(logEvent);
                    }

                    yield return batch;

                    await Task.Delay(_batchInterval, cancellationToken);
                }
            }
            finally
            {
                lock (_lock)
                {
                    _subscribers.Remove(subscriber);
                }
            }
        }

        private void AddRecentEvent(Queue<LogEventDto> recentEvents, LogEventDto logEvent)
        {
            if (recentEvents.Count == _recentEventCapacity)
            {
                recentEvents.Dequeue();
            }

            recentEvents.Enqueue(logEvent);
        }
    }
}
