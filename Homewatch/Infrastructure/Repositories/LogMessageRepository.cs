using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.LogEventDtos;
using Homewatch.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Homewatch.Infrastructure.Repositories
{
    public class LogMessageRepository : ILogMessageRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public LogMessageRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task<List<LogEventDto>> GetLatestLogEventsAsync(DateTime startUtc, DateTime endUtc, string? category, LogLevel? minimumLogLevel, int maximumCount)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            var query = dbContext.LogMessages
                .AsNoTracking()
                .Where(x => x.TimestampUTC >= startUtc && x.TimestampUTC <= endUtc);

            if (category != null)
            {
                query = query.Where(x => x.Category == category);
            }

            if (minimumLogLevel != null)
            {
                query = query.Where(x => x.LogLevel >= minimumLogLevel);
            }

            return await query
                .OrderByDescending(x => x.TimestampUTC)
                .Take(maximumCount)
                .Select(x => new LogEventDto
                {
                    TimestampUtc = x.TimestampUTC,
                    LogLevel = x.LogLevel,
                    Category = x.Category,
                    Message = x.Message,
                    Exception = x.Exception
                })
                .ToListAsync();
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.LogMessages
                .Select(x => x.Category)
                .Distinct()
                .ToListAsync();
        }

        public async Task<int> DeleteLogMessagesOlderThanAsync(DateTime cutoffUtc)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.LogMessages
                .Where(x => x.TimestampUTC < cutoffUtc)
                .ExecuteDeleteAsync();
        }
    }
}
