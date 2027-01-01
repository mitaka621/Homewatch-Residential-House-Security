using MapsterMapper;
using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class DeviceTypeRepository : IDeviceTypeRepository
    {
        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;
        private readonly IMapper _mapper;

        public DeviceTypeRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper)
        {
            _dbContextFactory = dbContextFactory;
            _mapper = mapper;
        }

        public async Task<Guid> CreateTypeAsync(CreateDeviceTypeDto dto)
        {
            var entity = _mapper.Map<DeviceType>(dto);

            await using var db = await _dbContextFactory.CreateDbContextAsync();

            db.DeviceTypes.Add(entity);

            await db.SaveChangesAsync();

            return entity.Id;
        }

        public async Task<bool> UpdateTypeAsync(UpdateDeviceTypeDto dto)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var result = await db.DeviceTypes
                .Where(x => x.Id == dto.Id)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(c => c.Name, dto.Name)
                    .SetProperty(c => c.Description, dto.Description)
                    .SetProperty(c => c.DeviceCategory, dto.DeviceCategory)
                    .SetProperty(c => c.IconName, dto.IconName)
                    .SetProperty(c => c.IconUpdatedAt, dto.IconUpdatedAt)
                    .SetProperty(c => c.Attributes, dto.Attributes)
                    .SetProperty(c => c.MainBoard, dto.MainBoard));

            return result != 0;
        }

        public async Task<bool> IsTypeInUseAsync(Guid typeId)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.Devices
                .AsNoTracking()
                .AnyAsync(x => x.DeviceTypeId == typeId);
        }

        public async Task<bool> DeleteTypeAsync(Guid typeId)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var result = await db.DeviceTypes
                .Where(x => x.Id == typeId)
                .ExecuteDeleteAsync();

            return result != 0;
        }

        public async Task<List<DeviceTypeDto>> GetAllTypesAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var result = await db.DeviceTypes
                .AsNoTracking()
                .Select(type => _mapper.Map<DeviceTypeDto>(type))
                .ToListAsync();

            return result;
        }

        public async Task<DeviceTypeDto?> GetByIdAsync(Guid typeId)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var entity = await db.DeviceTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == typeId);

            if (entity == null)
            {
                return null;
            }

            return _mapper.Map<DeviceTypeDto>(entity);
        }

        public async Task<bool> DoesExistByNameAsync(string name, Guid? excludedTypeId = null)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.DeviceTypes
                .AsNoTracking()
                .AnyAsync(x => x.Name == name && x.Id != excludedTypeId);
        }

        public async Task<DeviceTypeCategories> GetDeviceCategoryAsync(Guid typeId)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var category = await db.DeviceTypes
                .AsNoTracking()
                .Where(x => x.Id == typeId)
                .Select(x => x.DeviceCategory)
                .FirstOrDefaultAsync();

            return category;
        }

        public async Task<DeviceTypePageDto> GetTypesPageAsync(DeviceTypeCategories? category, string? name, int startIndex, int count, CancellationToken cancellationToken)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<DeviceType> query = db.DeviceTypes.AsNoTracking();

            if (category.HasValue)
            {
                query = query.Where(x => x.DeviceCategory == category.Value);
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                query = query.Where(x => x.Name.Contains(name));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var entities = await query
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Id)
                .Skip(startIndex)
                .Take(count)
                .ToListAsync(cancellationToken);

            return new DeviceTypePageDto
            {
                Items = _mapper.Map<List<DeviceTypeDto>>(entities),
                TotalCount = totalCount,
            };
        }

        public async Task<Dictionary<DeviceTypeCategories, int>> GetTypeCountsByCategoryAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.DeviceTypes
                .AsNoTracking()
                .GroupBy(x => x.DeviceCategory)
                .Select(group => new { Category = group.Key, Count = group.Count() })
                .ToDictionaryAsync(x => x.Category, x => x.Count);
        }

        public async Task<List<string>> GetMainBoardsAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.DeviceTypes
                .AsNoTracking()
                .Where(x => x.MainBoard != null)
                .Select(x => x.MainBoard!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }
    }
}
