using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.RemoteStorageDtos;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class RemoteStorageSyncSampleRepository : IRemoteStorageSyncSampleRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public RemoteStorageSyncSampleRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task SaveSamplesAsync(List<RemoteStorageSyncSampleDto> samples)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            db.RemoteStorageSyncSamples.AddRange(samples.Select(x => new RemoteStorageSyncSample
            {
                RemoteStorageTargetId = x.TargetId,
                TimestampUtc = x.TimestampUtc,
                LoadPercent = x.LoadPercent,
                PendingChunkCount = x.PendingChunkCount
            }));

            await db.SaveChangesAsync();
        }

        public async Task<List<RemoteStorageSyncSampleDto>> GetHistoryAsync(Guid targetId, DateTime startUtc, DateTime endUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.RemoteStorageSyncSamples
                .AsNoTracking()
                .Where(x => x.RemoteStorageTargetId == targetId && x.TimestampUtc >= startUtc && x.TimestampUtc <= endUtc)
                .OrderBy(x => x.TimestampUtc)
                .Select(x => new RemoteStorageSyncSampleDto
                {
                    TargetId = x.RemoteStorageTargetId,
                    TimestampUtc = x.TimestampUtc,
                    LoadPercent = x.LoadPercent,
                    PendingChunkCount = x.PendingChunkCount
                })
                .ToListAsync();
        }
    }
}
