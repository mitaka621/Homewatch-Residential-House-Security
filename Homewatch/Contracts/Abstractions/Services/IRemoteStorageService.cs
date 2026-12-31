using Homewatch.Contracts.Dtos.RemoteStorageDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IRemoteStorageService
    {
        Task<List<RemoteStorageTargetModel>> GetTargetsAsync();

        Task<RemoteStorageTargetDto?> GetEnabledTargetAsync(Guid remoteTargetId);

        Task<RemoteStorageOperationResultDto> SaveTargetAsync(RemoteStorageTargetModel target);

        Task SetLoadNotificationThresholdAsync(Guid targetId, int thresholdPercent);

        Task<RemoteStorageOperationResultDto> VerifyTargetAsync(RemoteStorageTargetModel target);

        Task<RemoteStorageOperationResultDto> DeleteTargetAsync(Guid targetId);

        Task<List<RemoteStorageSyncSampleDto>> GetSyncHistoryAsync(Guid targetId, DateTime startUtc, DateTime endUtc);
    }
}
