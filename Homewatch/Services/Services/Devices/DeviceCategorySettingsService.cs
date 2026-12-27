using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using MapsterMapper;
using Microsoft.AspNetCore.Components.Forms;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceCategorySettingsService : IDeviceCategorySettingsService
    {
        private readonly IDeviceCategorySettingsRepository _deviceCategorySettingsRepository;
        private readonly IDeviceTypeVideoStorageService _deviceTypeVideoStorageService;
        private readonly IMapper _mapper;
        private readonly HashSet<DeviceTypeCategories> _categoriesWithTelemetry;

        public DeviceCategorySettingsService(
            IDeviceCategorySettingsRepository deviceCategorySettingsRepository,
            IDeviceTypeVideoStorageService deviceTypeVideoStorageService,
            IEnumerable<IDeviceTelemetryRepository> deviceTelemetryRepositories,
            IMapper mapper)
        {
            _deviceCategorySettingsRepository = deviceCategorySettingsRepository;
            _deviceTypeVideoStorageService = deviceTypeVideoStorageService;
            _mapper = mapper;
            _categoriesWithTelemetry = deviceTelemetryRepositories.Select(x => x.DeviceCategory).ToHashSet();
        }

        public async Task<List<DeviceCategorySettingsModel>> GetAllAsync()
        {
            var savedSettings = (await _deviceCategorySettingsRepository.GetAllAsync()).ToDictionary(x => x.DeviceCategory);

            return Enum.GetValues<DeviceTypeCategories>()
                .Select(category => MapToModel(savedSettings.GetValueOrDefault(category) ?? new DeviceCategorySettingsDto { DeviceCategory = category }))
                .ToList();
        }

        public async Task UpdateCommunicationSettingsAsync(DeviceTypeCategories category, CommunicationPeriod expectedCommunicationPeriod, MissedCommunicationAction missedCommunicationAction)
        {
            await _deviceCategorySettingsRepository.UpdateCommunicationSettingsAsync(category, expectedCommunicationPeriod, missedCommunicationAction);
        }

        public async Task UpdateTelemetryRetentionAsync(DeviceTypeCategories category, RetentionPeriod telemetryRetention)
        {
            await _deviceCategorySettingsRepository.UpdateTelemetryRetentionAsync(category, telemetryRetention);
        }

        public async Task UpdatePreviewVideoAsync(DeviceTypeCategories category, IBrowserFile file, CancellationToken cancellationToken)
        {
            var newVideoName = await _deviceTypeVideoStorageService.SaveAsync(file, cancellationToken);
            string? previousVideoName;

            try
            {
                previousVideoName = await _deviceCategorySettingsRepository.ReplacePreviewVideoAsync(category, newVideoName, DateTime.UtcNow);
            }
            catch
            {
                await _deviceTypeVideoStorageService.DeleteAsync(newVideoName);
                throw;
            }

            await _deviceTypeVideoStorageService.DeleteAsync(previousVideoName);
        }

        private DeviceCategorySettingsModel MapToModel(DeviceCategorySettingsDto settings)
        {
            var model = _mapper.Map<DeviceCategorySettingsModel>(settings);

            model.IsTelemetrySaved = _categoriesWithTelemetry.Contains(settings.DeviceCategory);

            return model;
        }
    }
}
