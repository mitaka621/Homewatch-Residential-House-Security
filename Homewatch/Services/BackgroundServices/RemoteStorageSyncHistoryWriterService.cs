using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.RemoteStorageDtos;
using Homewatch.Contracts.Enums;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Homewatch.Core.BackgroundServices
{
    public class RemoteStorageSyncHistoryWriterService : BackgroundService
    {
        private readonly TimeSpan _saveInterval = TimeSpan.FromMinutes(1);

        private readonly IRemoteStorageSyncMonitor _remoteStorageSyncMonitor;
        private readonly IRemoteStorageSyncSampleRepository _remoteStorageSyncSampleRepository;
        private readonly ILogger<RemoteStorageSyncHistoryWriterService> _logger;

        public RemoteStorageSyncHistoryWriterService(
            IRemoteStorageSyncMonitor remoteStorageSyncMonitor,
            IRemoteStorageSyncSampleRepository remoteStorageSyncSampleRepository,
            ILogger<RemoteStorageSyncHistoryWriterService> logger)
        {
            _remoteStorageSyncMonitor = remoteStorageSyncMonitor;
            _remoteStorageSyncSampleRepository = remoteStorageSyncSampleRepository;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(_saveInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await SaveSamplesAsync();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        private async Task SaveSamplesAsync()
        {
            var timestampUtc = DateTime.UtcNow;

            var samples = _remoteStorageSyncMonitor.GetSyncStatuses()
                .Where(x => x.State != RemoteStorageSyncState.Measuring)
                .Select(x => new RemoteStorageSyncSampleDto
                {
                    TargetId = x.TargetId,
                    TimestampUtc = timestampUtc,
                    LoadPercent = x.LoadPercent,
                    PendingChunkCount = x.PendingChunkCount
                })
                .ToList();

            if (samples.Count == 0)
            {
                return;
            }

            try
            {
                await _remoteStorageSyncSampleRepository.SaveSamplesAsync(samples);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to save the sync history of {Count} remote storage targets.", samples.Count);
            }
        }
    }
}
