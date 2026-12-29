using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.SecurityDtos;
using Homewatch.Contracts.Dtos.VentFanDtos;
using Microsoft.Extensions.Logging;

namespace Homewatch.Core.Services.Devices
{
    public class VentFanGroupControlService : IVentFanGroupControlService
    {
        private const string _isRunningConfigurationName = "isRunning";
        private const int _maximumStoredReportAgeMinutes = 2;

        private readonly IVentFanGroupRepository _ventFanGroupRepository;
        private readonly IVentFanTelemetryRepository _ventFanTelemetryRepository;
        private readonly IDeviceCommandDispatcher _deviceCommandDispatcher;
        private readonly ILogger<VentFanGroupControlService> _logger;

        private readonly SemaphoreSlim _groupsLock = new(1, 1);

        public event Action? OnGroupsChanged;

        public VentFanGroupControlService(
            IVentFanGroupRepository ventFanGroupRepository,
            IVentFanTelemetryRepository ventFanTelemetryRepository,
            IDeviceCommandDispatcher deviceCommandDispatcher,
            ILogger<VentFanGroupControlService> logger)
        {
            _ventFanGroupRepository = ventFanGroupRepository;
            _ventFanTelemetryRepository = ventFanTelemetryRepository;
            _deviceCommandDispatcher = deviceCommandDispatcher;
            _logger = logger;
        }

        public async Task HandleReportAsync(VentFanPayloadDto report)
        {
            var isDecisionChanged = false;

            await _groupsLock.WaitAsync();

            try
            {
                if (!await _ventFanGroupRepository.IsMasterFanAsync(report.DeviceId))
                {
                    return;
                }

                var group = await _ventFanGroupRepository.GetGroupByFanAsync(report.DeviceId);

                if (group == null)
                {
                    return;
                }

                isDecisionChanged = await UpdateDecisionAsync(group, report.TemperatureCelsius);

                if (isDecisionChanged)
                {
                    SendRunningState(group.Fans.Select(x => x.DeviceId), group.IsVentilating);
                }
            }
            finally
            {
                _groupsLock.Release();
            }

            if (isDecisionChanged)
            {
                NotifyGroupsChanged();
            }
        }

        public async Task<bool> ChangeGroupsAsync(Func<Task<bool>> change)
        {
            await _groupsLock.WaitAsync();

            try
            {
                var previousVentilatingFans = GetVentilatingFans(await _ventFanGroupRepository.GetGroupsAsync());

                if (!await change())
                {
                    return false;
                }

                var groups = await _ventFanGroupRepository.GetGroupsAsync();

                foreach (var group in groups)
                {
                    await UpdateDecisionFromStoredReportAsync(group);
                }

                var ventilatingFans = GetVentilatingFans(groups);

                SendRunningState(previousVentilatingFans.Except(ventilatingFans), false);
                SendRunningState(ventilatingFans.Except(previousVentilatingFans), true);
            }
            finally
            {
                _groupsLock.Release();
            }

            NotifyGroupsChanged();

            return true;
        }

        public async Task<bool> SyncRunningStateAsync(Guid fanId)
        {
            await _groupsLock.WaitAsync();

            try
            {
                if (!await _ventFanGroupRepository.IsPairedVentFanAsync(fanId))
                {
                    return false;
                }

                var group = await _ventFanGroupRepository.GetGroupByFanAsync(fanId);

                return TrySendRunningState(fanId, group?.IsVentilating ?? false);
            }
            finally
            {
                _groupsLock.Release();
            }
        }

        private async Task UpdateDecisionFromStoredReportAsync(VentFanGroupDto group)
        {
            var masterFanId = GetMasterFanId(group);

            if (masterFanId == null)
            {
                return;
            }

            var report = (await _ventFanTelemetryRepository.GetLatestTelemetryAsync(masterFanId.Value, 1)).FirstOrDefault();

            if (report == null || DateTime.UtcNow - report.LoggedTimeUTC > TimeSpan.FromMinutes(_maximumStoredReportAgeMinutes))
            {
                return;
            }

            await UpdateDecisionAsync(group, report.TemperatureCelsius);
        }

        private async Task<bool> UpdateDecisionAsync(VentFanGroupDto group, double? temperatureCelsius)
        {
            if (temperatureCelsius == null)
            {
                return false;
            }

            var isVentilating = group.IsVentilating
                ? temperatureCelsius > group.StopTemperatureCelsius
                : temperatureCelsius >= group.StartTemperatureCelsius;

            if (isVentilating == group.IsVentilating || !await _ventFanGroupRepository.SetVentilatingAsync(group.Id, isVentilating))
            {
                return false;
            }

            group.IsVentilating = isVentilating;

            _logger.LogInformation(
                "Vent fan group {GroupId}: {TemperatureCelsius} degrees Celsius, {Decision} the fans",
                group.Id,
                temperatureCelsius,
                isVentilating ? "starting" : "stopping");

            return true;
        }

        private void SendRunningState(IEnumerable<Guid> fanIds, bool isRunning)
        {
            foreach (var fanId in fanIds)
            {
                TrySendRunningState(fanId, isRunning);
            }
        }

        private bool TrySendRunningState(Guid fanId, bool isRunning)
        {
            return _deviceCommandDispatcher.TryEnqueueConfig(fanId, new DeviceEspConfigDto { ConfigurationPropertyName = _isRunningConfigurationName, Value = isRunning });
        }

        private Guid? GetMasterFanId(VentFanGroupDto group)
        {
            return group.Fans.FirstOrDefault(x => x.IsMaster)?.DeviceId;
        }

        private HashSet<Guid> GetVentilatingFans(List<VentFanGroupDto> groups)
        {
            return groups
                .Where(x => x.IsVentilating)
                .SelectMany(x => x.Fans)
                .Select(x => x.DeviceId)
                .ToHashSet();
        }

        private void NotifyGroupsChanged()
        {
            foreach (var handler in OnGroupsChanged?.GetInvocationList().Cast<Action>() ?? [])
            {
                try
                {
                    handler();
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Vent fan groups handler failed");
                }
            }
        }
    }
}
