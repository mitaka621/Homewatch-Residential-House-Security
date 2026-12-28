using Homewatch.Contracts.Dtos.LogEventDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface ILogEventBroadcaster
    {
        DateTime StartedUtc { get; }

        List<LogEventDto> GetRecentDatabaseEvents();

        //the first batch always contains the recent events, even when there are none
        IAsyncEnumerable<List<LogEventDto>> SubscribeAsync(CancellationToken cancellationToken);
    }
}
