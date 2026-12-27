using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Infrastructure.Data;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories.PerDeviceRepository
{
    public class VentFanRepository : DeviceRepository, IVentFanRepository
    {
        public VentFanRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper) : base(dbContextFactory, mapper) { }

        public async Task<List<DeviceDto>> GetAllVentFansWithTypeAsync(DeviceFilterModel filterModel)
        {
            await using var db = await DbContextFactory.CreateDbContextAsync();

            return await GetDeviceBaseFilterQuery(db, filterModel)
                .Where(x => x.DeviceType.DeviceCategory == DeviceTypeCategories.VentFan)
                .Select(x => new DeviceDto()
                {
                    Id = x.Id,
                    Fingerprint = x.Fingerprint,
                    PairStatus = x.PairStatus,
                    PublicKey = x.PublicKey,
                    CreatedAt = x.CreatedAt,
                    Ipv4Address = x.Ipv4Address,
                    Name = x.Name,
                    UpdatedAt = x.UpdatedAt,
                    DeviceType = Mapper.Map<DeviceTypeDto>(x.DeviceType)
                })
                .ToListAsync();
        }
    }
}
