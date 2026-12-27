using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class DeviceCategorySettingsRepository : IDeviceCategorySettingsRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public DeviceCategorySettingsRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
        }

        public async Task<List<DeviceCategorySettingsDto>> GetAllAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var entities = await db.DeviceCategorySettings
                .AsNoTracking()
                .ToListAsync();

            return _mapper.Map<List<DeviceCategorySettingsDto>>(entities);
        }

        public async Task UpdateCommunicationSettingsAsync(DeviceTypeCategories category, CommunicationPeriod expectedCommunicationPeriod, MissedCommunicationAction missedCommunicationAction)
        {
            await UpdateAsync(category, settings =>
            {
                settings.ExpectedCommunicationPeriod = expectedCommunicationPeriod;
                settings.MissedCommunicationAction = missedCommunicationAction;
            });
        }

        public async Task UpdateTelemetryRetentionAsync(DeviceTypeCategories category, RetentionPeriod telemetryRetention)
        {
            await UpdateAsync(category, settings => settings.TelemetryRetention = telemetryRetention);
        }

        public async Task<string?> ReplacePreviewVideoAsync(DeviceTypeCategories category, string previewVideoName, DateTime updatedAt)
        {
            string? previousVideoName = null;

            await UpdateAsync(category, settings =>
            {
                previousVideoName = settings.PreviewVideoName;

                settings.PreviewVideoName = previewVideoName;
                settings.PreviewVideoUpdatedAt = updatedAt;
            });

            return previousVideoName;
        }

        private async Task UpdateAsync(DeviceTypeCategories category, Action<DeviceCategorySettings> applyChanges)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var settings = await db.DeviceCategorySettings.FirstOrDefaultAsync(x => x.DeviceCategory == category);

            if (settings == null)
            {
                settings = new DeviceCategorySettings { DeviceCategory = category };
                db.DeviceCategorySettings.Add(settings);
            }

            applyChanges(settings);

            await db.SaveChangesAsync();
        }
    }
}
