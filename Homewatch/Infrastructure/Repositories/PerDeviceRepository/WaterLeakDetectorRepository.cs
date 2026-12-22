using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Dtos.WaterLeakDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Infrastructure.Data;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories.PerDeviceRepository
{
    public class WaterLeakDetectorRepository : DeviceRepository, IWaterLeakDetectorRepository
    {
        public WaterLeakDetectorRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper) : base(dbContextFactory, mapper) { }

        public async Task<List<WaterLeakDetectorDto>> GetAllWaterLeakDetectorsWithTypeAndLatestTelemetryAsync(DeviceFilterModel filterModel)
        {
            var db = await DbContextFactory.CreateDbContextAsync();

            var query = GetDeviceBaseFilterQuery(db, filterModel)
                .Where(x => x.DeviceType.DeviceCategory == DeviceTypeCategories.WaterLeak)
                .Select(x => new WaterLeakDetectorDto()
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
                    LatestTelemetry = x.WaterLeakTelemetries!.OrderByDescending(t => t.LoggedTimeUTC).Select(t => new WaterLeakShortPayloadDto()
                    {
                        BatteryStateOfChargePercent = t.BatteryStateOfChargePercent,
                        BatteryVoltage = t.BatteryVoltage,
                        BootCount = t.BootCount,
                        IsLeakActive = t.IsLeakActive,
                        RopeResistanceKiloohms = t.RopeResistanceKiloohms,
                        RopeSenseMillivolts = t.RopeSenseMillivolts,
                        LoggedTimeUTC = t.LoggedTimeUTC,
                    }).FirstOrDefault()
                        ?? new()
                });

            return await query.ToListAsync();
        }
    }
}
