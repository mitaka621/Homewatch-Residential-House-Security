using Homewatch.Contracts.Dtos.LogEventDtos;
using Microsoft.Extensions.Logging;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface ILogEventService
    {
        Task<List<LogEventDto>> GetLatestLogEventsAsync(DateTime startUtc, DateTime endUtc, string? category, LogLevel? minimumLogLevel, int maximumCount);

        Task<List<string>> GetCategoriesAsync();
    }
}
