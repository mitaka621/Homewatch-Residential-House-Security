using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Dtos.TelemetryDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Repositories
{
    public class CameraTelemetryRepository : ICameraTelemetryRepository, IDeviceTelemetryRepository
    {
        private const int _deletionBatchSize = 10000;

        private readonly IDbContextFactory<HomewatchDBContext> _dbContextFactory;

        public DeviceTypeCategories DeviceCategory => DeviceTypeCategories.Camera;

        public CameraTelemetryRepository(IDbContextFactory<HomewatchDBContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task<Dictionary<Guid, DateTime>> GetLatestTelemetryTimesAsync()
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            return await db.Devices
                .AsNoTracking()
                .Where(x => x.DeviceType.DeviceCategory == DeviceCategory)
                .Select(x => new
                {
                    x.Id,
                    LatestTelemetryTime = db.CameraTelemetry.Where(t => t.CameraId == x.Id).Max(t => (DateTime?)t.TimestampUtc)
                })
                .Where(x => x.LatestTelemetryTime != null)
                .ToDictionaryAsync(x => x.Id, x => x.LatestTelemetryTime!.Value);
        }

        public async Task<int> DeleteTelemetryOlderThanAsync(Guid deviceId, DateTime cutoffUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var deletedCount = 0;
            int batchCount;

            do
            {
                batchCount = await db.CameraTelemetry
                    .Where(x => x.CameraId == deviceId && x.TimestampUtc < cutoffUtc)
                    .OrderBy(x => x.TimestampUtc)
                    .Take(_deletionBatchSize)
                    .ExecuteDeleteAsync();

                deletedCount += batchCount;
            }
            while (batchCount == _deletionBatchSize);

            return deletedCount;
        }

        public async Task<CameraTelemetryAveragesDto> GetAveragesAsync(Guid cameraId, DateTime startUtc, DateTime endUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var query = db.CameraTelemetry
                .AsNoTracking()
                .Where(x => x.CameraId == cameraId && x.TimestampUtc >= startUtc && x.TimestampUtc <= endUtc);

            var sampleCount = await query.CountAsync();

            if (sampleCount == 0)
            {
                return new CameraTelemetryAveragesDto();
            }

            var aggregate = await query
                .GroupBy(_ => 1)
                .Select(g => new CameraTelemetryAveragesDto
                {
                    SampleCount = g.Count(),
                    AvgFps = g.Average(x => x.Fps),
                    AvgCaptureMs = g.Average(x => x.AvgCaptureMs),
                    AvgEncryptMs = g.Average(x => x.AvgEncryptMs),
                    AvgSendMs = g.Average(x => x.AvgSendMs),
                    AvgFrameKB = g.Average(x => x.AvgFrameKB),
                    AvgBufferReadyPercent = g.Average(x => x.BufferReadyPercent),
                    AvgTemperatureC = g.Average(x => x.TemperatureC),
                    AvgHumidityPercent = g.Average(x => x.HumidityPercent),
                    AvgDewPointC = g.Average(x => x.DewPointC),
                    AvgLightSensorValue = g.Average(x => x.LightSensorValue),
                    TotalFailedSends = g.Max(x => x.FailedSends),
                    TotalCaptureFailures = g.Max(x => x.CaptureFailures)
                })
                .FirstAsync();

            return aggregate;
        }

        public async IAsyncEnumerable<CameraTelemetrySampleDto> GetHistoryAsync(Guid cameraId, DateTime startUtc, DateTime endUtc)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();

            var history = db.CameraTelemetry
                .AsNoTracking()
                .Where(x => x.CameraId == cameraId && x.TimestampUtc >= startUtc && x.TimestampUtc <= endUtc)
                .OrderBy(x => x.TimestampUtc)
                .Select(x => new CameraTelemetrySampleDto
                {
                    TimestampUtc = x.TimestampUtc,
                    Fps = x.Fps,
                    AvgCaptureMs = x.AvgCaptureMs,
                    AvgEncryptMs = x.AvgEncryptMs,
                    AvgSendMs = x.AvgSendMs,
                    AvgFrameKB = x.AvgFrameKB,
                    BufferReadyPercent = x.BufferReadyPercent,
                    FrameCount = x.FrameCount,
                    FailedSends = x.FailedSends,
                    CaptureFailures = x.CaptureFailures,
                    TemperatureC = x.TemperatureC,
                    HumidityPercent = x.HumidityPercent,
                    DewPointC = x.DewPointC,
                    TempHumiditySensorPresent = x.TempHumiditySensorPresent
                })
                .AsAsyncEnumerable();

            await foreach (var sample in history)
            {
                yield return sample;
            }
        }
    }
}
