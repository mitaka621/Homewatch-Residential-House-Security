using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.SystemSettingsDtos;
using Homewatch.Contracts.Models;

namespace Homewatch.Core.Services.SystemServices
{
    public class SystemSettingsService : ISystemSettingsService
    {
        private readonly ISystemSettingsRepository _systemSettingsRepository;

        public SystemSettingsService(ISystemSettingsRepository systemSettingsRepository)
        {
            _systemSettingsRepository = systemSettingsRepository;
        }

        public async Task<SystemSettingsDto> GetSystemSettingsAsync()
        {
            return await _systemSettingsRepository.GetSystemSettingsAsync();
        }

        public async Task<bool> UpdateVideoRetentionSettingsAsync(VideoRetentionSettingsModel model)
        {
            return await _systemSettingsRepository.UpdateVideoRetentionSettingsAsync(model);
        }

        public async Task<bool> UpdateRemoteStorageSettingsAsync(RemoteStorageSettingsModel model)
        {
            return await _systemSettingsRepository.UpdateRemoteStorageSettingsAsync(model);
        }

        public async Task<bool> UpdateSecuritySettingsAsync(SecuritySettingsModel model)
        {
            return await _systemSettingsRepository.UpdateSecuritySettingsAsync(model);
        }

        public async Task<bool> UpdateNotificationCleanupSettingsAsync(NotificationCleanupSettingsModel model)
        {
            return await _systemSettingsRepository.UpdateNotificationCleanupSettingsAsync(model);
        }

        public async Task<bool> UpdateLogSettingsAsync(LogSettingsModel model)
        {
            return await _systemSettingsRepository.UpdateLogSettingsAsync(model);
        }
    }
}
