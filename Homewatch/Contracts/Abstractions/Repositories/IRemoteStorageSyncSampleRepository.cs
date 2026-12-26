using Homewatch.Contracts.Dtos.RemoteStorageDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IRemoteStorageSyncSampleRepository
    {
        Task SaveSamplesAsync(List<RemoteStorageSyncSampleDto> samples);

        Task<List<RemoteStorageSyncSampleDto>> GetHistoryAsync(Guid targetId, DateTime startUtc, DateTime endUtc);
    }
}
