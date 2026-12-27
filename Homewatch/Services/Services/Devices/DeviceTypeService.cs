using MapsterMapper;
using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Core.Utilities;
using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;

namespace Homewatch.Core.Services.Devices
{
    public class DeviceTypeService : IDeviceTypeService
    {
        private readonly IDeviceTypeRepository _deviceTypeRepository;
        private readonly IDeviceTypeIconStorageService _deviceTypeIconStorageService;
        private readonly IMapper _mapper;

        private readonly string _defaultIconName;

        public DeviceTypeService(
            IDeviceTypeRepository deviceTypeRepository,
            IDeviceTypeIconStorageService deviceTypeIconStorageService,
            IMapper mapper,
            IConfiguration configuration)
        {
            _deviceTypeRepository = deviceTypeRepository;
            _deviceTypeIconStorageService = deviceTypeIconStorageService;
            _mapper = mapper;

            _defaultIconName = configuration.GetSection("DeviceTypeIconsConfig")["DefaultIconName"]
                ?? throw new ArgumentNullException("DeviceTypeIconsConfig:DefaultIconName not configured");
        }

        public async Task<List<DeviceTypeDisplayModel>> GetAllDeviceTypesAsync()
        {
            var deviceTypes = await _deviceTypeRepository.GetAllTypesAsync();

            return deviceTypes
                .Select(dto =>
                {
                    var model = _mapper.Map<DeviceTypeDisplayModel>(dto);
                    return model;
                })
                .ToList();
        }

        public async Task<Guid> CreateDeviceTypeAsync(CreateDeviceTypeModel model, CancellationToken ct)
        {
            if (!MiscUtilities.ValidateModel(model, out ICollection<ValidationResult> validationResults))
            {
                throw new ArgumentException(string.Join(", ", validationResults.Where(x => !string.IsNullOrEmpty(x.ErrorMessage)).Select(v => v.ErrorMessage)));
            }

            if (await _deviceTypeRepository.DoesExistByNameAsync(model.Name))
            {
                throw new InvalidOperationException($"A device type named '{model.Name}' already exists.");
            }

            var iconName = _defaultIconName;

            try
            {
                if (model.IconFile != null)
                {
                    iconName = await _deviceTypeIconStorageService.SaveAsync(model.IconFile, ct);
                }

                return await _deviceTypeRepository.CreateTypeAsync(new CreateDeviceTypeDto
                {
                    Name = model.Name,
                    IconName = iconName,
                    IconUpdatedAt = DateTime.UtcNow,
                    Attributes = model.Attributes,
                    MainBoard = NormalizeMainBoard(model.MainBoard),
                    DeviceCategory = model.DeviceCategory,
                    Description = model.Description,
                });
            }
            catch
            {
                await _deviceTypeIconStorageService.DeleteAsync(iconName);
                throw;
            }
        }

        public async Task<bool> UpdateDeviceTypeAsync(Guid deviceTypeId, CreateDeviceTypeModel model, CancellationToken ct)
        {
            if (!MiscUtilities.ValidateModel(model, out ICollection<ValidationResult> validationResults))
            {
                throw new ArgumentException(string.Join(", ", validationResults.Where(x => !string.IsNullOrEmpty(x.ErrorMessage)).Select(v => v.ErrorMessage)));
            }

            var existing = await _deviceTypeRepository.GetByIdAsync(deviceTypeId);
            if (existing is null)
            {
                return false;
            }

            if (await _deviceTypeRepository.DoesExistByNameAsync(model.Name, deviceTypeId))
            {
                throw new InvalidOperationException($"A device type named '{model.Name}' already exists.");
            }

            if (existing.DeviceCategory != model.DeviceCategory && await _deviceTypeRepository.IsTypeInUseAsync(deviceTypeId))
            {
                throw new InvalidOperationException("The category cannot be changed while devices are using this device type.");
            }

            string? newIconName = null;
            var updated = false;

            try
            {
                if (model.IconFile != null)
                {
                    newIconName = await _deviceTypeIconStorageService.SaveAsync(model.IconFile, ct);
                }

                updated = await _deviceTypeRepository.UpdateTypeAsync(new UpdateDeviceTypeDto
                {
                    Id = deviceTypeId,
                    Name = model.Name,
                    IconName = newIconName ?? existing.IconName,
                    IconUpdatedAt = newIconName == null ? existing.IconUpdatedAt : DateTime.UtcNow,
                    Attributes = model.Attributes,
                    MainBoard = NormalizeMainBoard(model.MainBoard),
                    DeviceCategory = model.DeviceCategory,
                    Description = model.Description,
                });
            }
            finally
            {
                if (!updated)
                {
                    await _deviceTypeIconStorageService.DeleteAsync(newIconName);
                }
            }

            if (updated && newIconName != null)
            {
                await _deviceTypeIconStorageService.DeleteAsync(existing.IconName);
            }

            return updated;
        }

        public async Task<bool> DeleteDeviceTypeAsync(Guid deviceTypeId)
        {
            var dto = await _deviceTypeRepository.GetByIdAsync(deviceTypeId);
            if (dto is null)
            {
                return false;
            }

            var deleted = await _deviceTypeRepository.DeleteTypeAsync(deviceTypeId);
            if (deleted)
            {
                await _deviceTypeIconStorageService.DeleteAsync(dto.IconName);
            }

            return deleted;
        }

        public Task<bool> DoesDeviceTypeExistByNameAsync(string name, Guid? excludedDeviceTypeId = null)
        {
            return _deviceTypeRepository.DoesExistByNameAsync(name, excludedDeviceTypeId);
        }

        public Task<bool> IsDeviceTypeInUseAsync(Guid deviceTypeId)
        {
            return _deviceTypeRepository.IsTypeInUseAsync(deviceTypeId);
        }

        public async Task<DeviceTypePageModel> GetDeviceTypesPageAsync(DeviceTypeCategories? category, string? name, int startIndex, int count, CancellationToken cancellationToken)
        {
            var page = await _deviceTypeRepository.GetTypesPageAsync(category, name?.Trim(), startIndex, count, cancellationToken);

            return new DeviceTypePageModel
            {
                Items = _mapper.Map<List<DeviceTypeDisplayModel>>(page.Items),
                TotalCount = page.TotalCount,
            };
        }

        public Task<Dictionary<DeviceTypeCategories, int>> GetDeviceTypeCountsByCategoryAsync()
        {
            return _deviceTypeRepository.GetTypeCountsByCategoryAsync();
        }

        public Task<List<string>> GetMainBoardsAsync()
        {
            return _deviceTypeRepository.GetMainBoardsAsync();
        }

        private string? NormalizeMainBoard(string? mainBoard)
        {
            return string.IsNullOrWhiteSpace(mainBoard) ? null : mainBoard.Trim();
        }
    }
}
