using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.SystemSettingsDtos;
using Homewatch.Contracts.Models;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class SystemSettingsRepository : ISystemSettingsRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public SystemSettingsRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task<SystemSettingsDto> GetSystemSettingsAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var settings = await db.SystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == HomewatchDBContext.SystemSettingsId);

            if (settings == null)
            {
                return new SystemSettingsDto();
            }

            return new SystemSettingsDto
            {
                EncodedVideoRetention = settings.EncodedVideoRetention,
                CameraChunkRetention = settings.CameraChunkRetention,
                SecurityMinFps = settings.SecurityMinFps,
                SecurityMaxTemperatureC = settings.SecurityMaxTemperatureC,
                SecurityMaxHumidityPercent = settings.SecurityMaxHumidityPercent,
                DismissedNotificationRetention = settings.DismissedNotificationRetention,
                LogRetention = settings.LogRetention,
                ParallelCopiesPerShare = settings.ParallelCopiesPerShare
            };
        }

        public async Task<bool> UpdateVideoRetentionSettingsAsync(VideoRetentionSettingsModel model)
        {
            return await UpdateAsync(settings =>
            {
                settings.EncodedVideoRetention = model.EncodedVideoRetention;
                settings.CameraChunkRetention = model.CameraChunkRetention;
            });
        }

        public async Task<bool> UpdateRemoteStorageSettingsAsync(RemoteStorageSettingsModel model)
        {
            return await UpdateAsync(settings =>
            {
                settings.ParallelCopiesPerShare = model.ParallelCopiesPerShare;
            });
        }

        public async Task<bool> UpdateSecuritySettingsAsync(SecuritySettingsModel model)
        {
            return await UpdateAsync(settings =>
            {
                settings.SecurityMinFps = model.SecurityMinFps;
                settings.SecurityMaxTemperatureC = model.SecurityMaxTemperatureC;
                settings.SecurityMaxHumidityPercent = model.SecurityMaxHumidityPercent;
            });
        }

        public async Task<bool> UpdateNotificationCleanupSettingsAsync(NotificationCleanupSettingsModel model)
        {
            return await UpdateAsync(settings =>
            {
                settings.DismissedNotificationRetention = model.DismissedNotificationRetention;
            });
        }

        public async Task<bool> UpdateLogSettingsAsync(LogSettingsModel model)
        {
            return await UpdateAsync(settings =>
            {
                settings.LogRetention = model.LogRetention;
            });
        }

        private async Task<bool> UpdateAsync(Action<SystemSettings> applyChanges)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var settings = await db.SystemSettings.FirstOrDefaultAsync(x => x.Id == HomewatchDBContext.SystemSettingsId);

            if (settings == null)
            {
                settings = new SystemSettings { Id = HomewatchDBContext.SystemSettingsId };
                db.SystemSettings.Add(settings);
            }

            applyChanges(settings);

            if (!db.ChangeTracker.HasChanges())
            {
                return true;
            }

            return await db.SaveChangesAsync() > 0;
        }
    }
}
