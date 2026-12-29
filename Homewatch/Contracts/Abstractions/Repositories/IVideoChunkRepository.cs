using Homewatch.Contracts.Dtos.RemoteStorageDtos;
using Homewatch.Contracts.Dtos.VideoChunkDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IVideoChunkRepository
    {
        Task<Guid> CreateVideoChunkAsync(CreateVideoChunkDto createVideoChunkDto);

        Task<Dictionary<Guid, List<VideoChunkShortInfoDto>>> GetVideoChunksForPeriodForCameraFromLocalStorageAsync(List<Guid> cameraId, DateTime startDate, DateTime endDate);

        Task<HashSet<DateTime>> GetFootageTimesAsync(List<Guid> cameraIds, DateTime startUtc, DateTime endUtc);

        Task<double> GetTotalVideoChinksSizeInMBAsync();

        Task<List<RecordedVideoHourDto>> GetRecordedVideoPerHourAsync(DateTime startUtc);

        Task<List<ExpiredVideoChunkDto>> GetExpiredVideoChunksAsync(DateTime expirationCutoffUtc);

        Task MarkVideoChunksAsDeletedInLocalStorageAsync(List<Guid> chunkIds);

        Task<List<VideoChunkReplicationItemDto>> GetUnreplicatedVideoChunksAsync(Guid targetId);

        Task<int> DeleteChunksWhichAreNotAvailbileInAnyStorageLocationAsync();
    }
}
