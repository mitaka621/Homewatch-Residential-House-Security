using Homewatch.Contracts.Dtos.LogEventDtos;
using Microsoft.Extensions.Logging;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface ILogMessageRepository
    {
        Task<List<LogEventDto>> GetLatestLogEventsAsync(DateTime startUtc, DateTime endUtc, string? category, LogLevel? minimumLogLevel, int maximumCount);

        Task<List<string>> GetCategoriesAsync();

        Task<int> DeleteLogMessagesOlderThanAsync(DateTime cutoffUtc);
    }
}
