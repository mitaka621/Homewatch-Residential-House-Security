using Homewatch.Contracts.Dtos.RemoteStorageDtos;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface IRemoteStorageTargetRepository
    {
        Task<List<RemoteStorageTargetDto>> GetTargetsAsync();

        Task<Dictionary<Guid, RemoteStorageTargetDto>> GetEnabledAsync();

        Task<RemoteStorageTargetDto?> GetTargetAsync(Guid targetId);

        Task<bool> DoesSharePathExistAsync(string path, params List<Guid> targetIdsToExcludeInSerach);

        Task SaveTargetAsync(RemoteStorageTargetDto target);

        Task UpdateTargetAsync(RemoteStorageTargetDto target);

        Task SetSyncEnabledAsync(Guid targetId, bool isSyncEnabled);

        Task SetLoadNotificationThresholdAsync(Guid targetId, int thresholdPercent);

        Task<bool> DeleteTargetAsync(Guid targetId);
    }
}
