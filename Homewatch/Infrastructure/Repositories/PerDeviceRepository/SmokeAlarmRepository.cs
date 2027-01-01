using MapsterMapper;
using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.DeviceTypeDtos;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Homewatch.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories.PerDeviceRepository
{
    public class SmokeAlarmRepository : DeviceRepository, ISmokeAlarmRepository
    {

        public SmokeAlarmRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory, IMapper mapper) : base(dbContextFactory, mapper) { }

        public async Task<List<SmokeAlarmDto>> GetAllSmokeAlarmsWithTypeAndLatestTelemetryAsync(DeviceFilterModel filterModel)
        {
            var db = await DbContextFactory.CreateDbContextAsync();

            var query = GetDeviceBaseFilterQuery(db, filterModel)
                .Where(x => x.DeviceType.DeviceCategory == DeviceTypeCategories.SmokeAlarm)
                .Select(x => new SmokeAlarmDto()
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
                    LatestTelemetry = x.SmokeAlarmTelemetries!.OrderByDescending(t => t.LoggedTimeUTC).Select(t => Mapper.Map<SmokeAlarmShortPayloadDto>(t)).FirstOrDefault()
                        ?? new()
                });

            return await query.ToListAsync();
        }

        public async Task<List<SmokeAlarmOverviewDto>> GetSmokeAlarmOverviewsAsync()
        {
            await using var db = await DbContextFactory.CreateDbContextAsync();

            return await db.SmokeAlarmDetectorConfigurations
                .AsNoTracking()
                .Where(x => x.Device.PairStatus == DevicePairStatus.Paired)
                .OrderBy(x => x.Device.CreatedAt)
                .ThenBy(x => x.DeviceId)
                .Select(x => new SmokeAlarmOverviewDto
                {
                    DeviceId = x.DeviceId,
                    Name = string.IsNullOrEmpty(x.Device.Name) ? x.DeviceId.ToString() : x.Device.Name,
                    CreatedAt = x.Device.CreatedAt,
                    TestInterval = x.TestInterval,
                    LastTestedAt = x.LastTestedAt,
                    TestReminderSentAt = x.TestReminderSentAt,
                    MinBatterySOCForAlert = x.MinBatterySOCForAlert,
                    MaxVoltageOverchargeWarning = x.MaxVoltageOverchargeWarning,
                    LatestTelemetry = x.Device.SmokeAlarmTelemetries!
                        .OrderByDescending(t => t.LoggedTimeUTC)
                        .Select(t => new SmokeAlarmDetectorPayloadDto
                        {
                            DeviceId = t.DeviceId,
                            LoggedTimeUTC = t.LoggedTimeUTC,
                            Event = t.Event,
                            IsTest = t.IsTest,
                            BatterySOCPercent = t.BatterySOCPercent,
                            BatteryVoltage = t.BatteryVoltage,
                            ChargingSenseVolts = t.ChargingSenseVolts,
                            IsCharging = t.IsCharging,
                            BootCount = t.BootCount,
                            DetectedAlarmBeepCount = t.DetectedAlarmBeepCount
                        })
                        .FirstOrDefault()
                })
                .ToListAsync();
        }
    }
}
