using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.RemoteStorageDtos;
using Homewatch.Contracts.Dtos.VideoChunkDtos;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class VideoChunkRepository : IVideoChunkRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public VideoChunkRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
        }

        public async Task<Guid> CreateVideoChunkAsync(CreateVideoChunkDto createVideoChunkDto)
        {
            var entity = _mapper.Map<VideoChunk>(createVideoChunkDto);

            await using var db = await _dbContextFactory.CreateDbContextAsync();
            db.VideoChunks.Add(entity);

            await db.SaveChangesAsync();

            return entity.Id;
        }

        public async Task<Dictionary<Guid, List<VideoChunkShortInfoDto>>> GetVideoChunksForPeriodForCameraFromLocalStorageAsync(List<Guid> cameraId, DateTime startDate, DateTime endDate)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var result = await db.VideoChunks
                .AsNoTracking()
                .Where(x => cameraId.Contains(x.DeviceId) && !x.IsDeletedFromLocalStorage)
                .Where(x => x.ChunkStartTime < endDate && x.ChunkEndTime > startDate)
                .GroupBy(x => x.DeviceId)
                .Select(g => new
                {
                    DeviceId = g.Key,
                    Chunks = g.OrderBy(c => c.ChunkStartTime)
                        .Select(c => _mapper.Map<VideoChunkShortInfoDto>(c))
                        .ToList()
                })
                .ToDictionaryAsync(g => g.DeviceId, g => g.Chunks);

            return result;
        }

        public async Task<HashSet<DateTime>> GetFootageTimesAsync(List<Guid> cameraIds, DateTime startUtc, DateTime endUtc)
        {
            int footagePeriodMinutes = 15;

            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var periods = await db.VideoChunks
                .Where(x => cameraIds.Contains(x.DeviceId) && x.ChunkEndTime > startUtc && x.ChunkStartTime < endUtc)
                .Where(x => !x.IsDeletedFromLocalStorage || x.VideoChunkReplications.Any(y => !y.IsDeleted && y.RemoteStorageTarget.IsSyncEnabled))
                .Select(x => new
                {
                    Start = EF.Functions.DateDiffMinute(startUtc, x.ChunkStartTime < startUtc ? startUtc : x.ChunkStartTime) / footagePeriodMinutes,
                    End = EF.Functions.DateDiffMinute(startUtc, (x.ChunkEndTime > endUtc ? endUtc : x.ChunkEndTime).AddMilliseconds(-1)) / footagePeriodMinutes
                })
                .Distinct()
                .ToListAsync();

            return periods
                .SelectMany(x => new[] { x.Start, x.End })
                .Select(x => startUtc.AddMinutes(x * footagePeriodMinutes))
                .ToHashSet();
        }

        public async Task<double> GetTotalVideoChinksSizeInMBAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();
            var result = await db.VideoChunks
                .Where(x => !x.IsDeletedFromLocalStorage)
                .SumAsync(x => x.SizeInMB);

            return result;
        }

        public async Task<List<RecordedVideoHourDto>> GetRecordedVideoPerHourAsync(DateTime startUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.VideoChunks
                .AsNoTracking()
                .Where(x => x.ChunkStartTime >= startUtc)
                .GroupBy(x => new { x.DeviceId, Hour = EF.Functions.DateDiffMinute(startUtc, x.ChunkStartTime) / 60 })
                .Select(x => new RecordedVideoHourDto
                {
                    DeviceId = x.Key.DeviceId,
                    StartUtc = startUtc.AddHours(x.Key.Hour),
                    SizeInMB = x.Sum(y => y.SizeInMB)
                })
                .ToListAsync();
        }

        public async Task<List<ExpiredVideoChunkDto>> GetExpiredVideoChunksAsync(DateTime expirationCutoffUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.VideoChunks
                .AsNoTracking()
                .Where(x => x.ChunkEndTime < expirationCutoffUtc && !x.IsDeletedFromLocalStorage)
                .Select(x => new ExpiredVideoChunkDto
                {
                    Id = x.Id,
                    DeviceId = x.DeviceId,
                    FileName = x.FileName
                })
                .ToListAsync();
        }

        public async Task MarkVideoChunksAsDeletedInLocalStorageAsync(List<Guid> chunkIds)
        {
            if (chunkIds.Count == 0)
            {
                return;
            }

            await using var db = await _dbContextFactory.CreateDbContextAsync();

            await db.VideoChunks
                .Where(x => chunkIds.Contains(x.Id))
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.IsDeletedFromLocalStorage, true));
        }

        public async Task<List<VideoChunkReplicationItemDto>> GetUnreplicatedVideoChunksAsync(Guid targetId)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.VideoChunks
                .AsNoTracking()
                .Where(x => !db.VideoChunkReplications.Any(r => r.RemoteStorageTargetId == targetId && r.VideoChunkId == x.Id))
                .OrderBy(x => x.ChunkStartTime)
                .Select(x => new VideoChunkReplicationItemDto
                {
                    VideoChunkId = x.Id,
                    DeviceId = x.DeviceId,
                    FileName = x.FileName,
                    ChunkEndTime = x.ChunkEndTime
                })
                .ToListAsync();
        }

        public async Task<int> DeleteChunksWhichAreNotAvailbileInAnyStorageLocationAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.VideoChunks
                 .Where(x => x.IsDeletedFromLocalStorage && x.VideoChunkReplications.All(x => x.IsDeleted))
                 .ExecuteDeleteAsync();
        }
    }
}
