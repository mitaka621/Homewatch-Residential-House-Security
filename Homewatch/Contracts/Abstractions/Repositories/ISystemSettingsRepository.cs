using Homewatch.Contracts.Dtos.SystemSettingsDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface ISystemSettingsRepository
    {
        Task<SystemSettingsDto> GetSystemSettingsAsync();

        Task<bool> UpdateVideoRetentionSettingsAsync(VideoRetentionSettingsModel model);

        Task<bool> UpdateRemoteStorageSettingsAsync(RemoteStorageSettingsModel model);

        Task<bool> UpdateSecuritySettingsAsync(SecuritySettingsModel model);

        Task<bool> UpdateNotificationCleanupSettingsAsync(NotificationCleanupSettingsModel model);

        Task<bool> UpdateLogSettingsAsync(LogSettingsModel model);
    }
}
