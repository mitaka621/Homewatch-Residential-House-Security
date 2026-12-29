using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Dtos.VentFanDtos;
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

        public async Task<List<VentFanDto>> GetAllVentFansWithTypeAndLatestTelemetryAsync(DeviceFilterModel filterModel)
        {
            await using var db = await DbContextFactory.CreateDbContextAsync();

            return await GetDeviceBaseFilterQuery(db, filterModel)
                .Where(x => x.DeviceType.DeviceCategory == DeviceTypeCategories.VentFan)
                .Select(x => new VentFanDto()
                {
                    Id = x.Id,
                    Fingerprint = x.Fingerprint,
                    PairStatus = x.PairStatus,
                    PublicKey = x.PublicKey,
                    CreatedAt = x.CreatedAt,
                    Ipv4Address = x.Ipv4Address,
                    Name = x.Name,
                    UpdatedAt = x.UpdatedAt,
                    DeviceType = Mapper.Map<DeviceTypeDto>(x.DeviceType),
                    FanType = db.VentFanConfigurations.Where(c => c.DeviceId == x.Id).Select(c => c.FanType).FirstOrDefault(),
                    LatestTelemetry = x.VentFanTelemetries!.OrderByDescending(t => t.LoggedTimeUTC).Select(t => new VentFanPayloadDto()
                    {
                        DoorState = t.DoorState,
                        IsDoorPositionAbnormal = t.IsDoorPositionAbnormal,
                        IsFanRunning = t.IsFanRunning,
                        IsFanJammed = t.IsFanJammed,
                        FanRevolutionsPerMinute = t.FanRevolutionsPerMinute,
                        TemperatureCelsius = t.TemperatureCelsius,
                        LoggedTimeUTC = t.LoggedTimeUTC,
                    }).FirstOrDefault()
                })
                .ToListAsync();
        }
    }
}
