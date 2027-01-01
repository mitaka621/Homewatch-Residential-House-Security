using Homewatch.Contracts.Abstractions.Repositories;
using Homewatch.Contracts.Abstractions.Services;
using Homewatch.Contracts.Dtos.AutomationDtos;
using Homewatch.Contracts.Enums;
using Homewatch.Contracts.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Homewatch.Core.Services.Automation
{
    public class AutomationService : IAutomationService
    {
        private readonly TimeSpan _finishedRunVisibleDuration = TimeSpan.FromSeconds(3);

        private readonly IAutomationRepository _automationRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IDeviceCommandDispatcher _deviceCommandDispatcher;
        private readonly IServiceProvider _serviceProvider;
        private readonly IHostApplicationLifetime _hostApplicationLifetime;
        private readonly ILogger<AutomationService> _logger;

        private readonly SemaphoreSlim _changeLock = new(1, 1);
        private readonly ConcurrentDictionary<AutomationRunKey, AutomationRunDto> _runs = new();

        public event Action<Guid>? OnAutomationChanged;

        public event Action<Guid>? OnRunChanged;

        public int MaximumActionCount => 8;

        public AutomationService(
            IAutomationRepository automationRepository,
            IDeviceRepository deviceRepository,
            IDeviceCommandDispatcher deviceCommandDispatcher,
            IServiceProvider serviceProvider,
            IHostApplicationLifetime hostApplicationLifetime,
            ILogger<AutomationService> logger)
        {
            _automationRepository = automationRepository;
            _deviceRepository = deviceRepository;
            _deviceCommandDispatcher = deviceCommandDispatcher;
            _serviceProvider = serviceProvider;
            _hostApplicationLifetime = hostApplicationLifetime;
            _logger = logger;
        }

        public async Task<DeviceAutomationDto?> GetAutomationAsync(Guid deviceId)
        {
            var automation = await _automationRepository.GetAutomationAsync(deviceId);

            if (automation != null)
            {
                automation.Events = (await GetHandlerAsync(deviceId))?.AutomationEvents ?? [];
                automation.AvailableActions = await GetAvailableActionsAsync();
            }

            return automation;
        }

        public AutomationRunDto? GetRun(Guid deviceId, AutomationEvent automationEvent)
        {
            return _runs.GetValueOrDefault(new AutomationRunKey(deviceId, automationEvent));
        }

        public async Task<bool> SetEnabledAsync(Guid deviceId, bool isEnabled)
        {
            return await ChangeAsync(deviceId, () => _automationRepository.SetEnabledAsync(deviceId, isEnabled));
        }

        public async Task<bool> AddActionAsync(Guid deviceId, AutomationEvent automationEvent, Guid targetDeviceId, AutomationActionType actionType)
        {
            var handler = await GetHandlerAsync(deviceId);
            var targetHandler = await GetHandlerAsync(targetDeviceId);

            if (handler?.AutomationEvents.Contains(automationEvent) != true || targetHandler?.AutomationActions.Contains(actionType) != true)
            {
                return false;
            }

            return await ChangeAsync(deviceId, () => _automationRepository.AddActionAsync(deviceId, automationEvent, targetDeviceId, actionType, MaximumActionCount));
        }

        public async Task<bool> RemoveActionAsync(Guid deviceId, Guid actionId)
        {
            return await ChangeAsync(deviceId, () => _automationRepository.RemoveActionAsync(deviceId, actionId));
        }

        public async Task<bool> MoveActionAsync(Guid deviceId, Guid actionId, bool isUp)
        {
            return await ChangeAsync(deviceId, () => _automationRepository.MoveActionAsync(deviceId, actionId, isUp));
        }

        public async Task<bool> TriggerAsync(Guid deviceId, AutomationEvent automationEvent)
        {
            try
            {
                var automation = await _automationRepository.GetAutomationAsync(deviceId);

                if (automation?.IsEnabled != true)
                {
                    return false;
                }

                var actions = automation.Actions.Where(x => x.Event == automationEvent).ToList();

                if (actions.Count == 0)
                {
                    return false;
                }

                var run = new AutomationRunDto { DeviceId = deviceId, Event = automationEvent, Actions = actions };

                if (!_runs.TryAdd(new AutomationRunKey(deviceId, automationEvent), run))
                {
                    return false;
                }

                _ = RunAsync(run);

                return true;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The {Event} automation of device {DeviceId} could not be started", automationEvent, deviceId);

                return false;
            }
        }

        private async Task<IDeviceSessionHandler?> GetHandlerAsync(Guid deviceId)
        {
            var deviceCategory = await _deviceRepository.GetDeviceCategoryAsync(deviceId);

            return _serviceProvider.GetServices<IDeviceSessionHandler>().FirstOrDefault(x => x.DeviceCategory == deviceCategory);
        }

        private async Task<List<AutomationActionDto>> GetAvailableActionsAsync()
        {
            var availableActions = new List<AutomationActionDto>();

            foreach (var handler in _serviceProvider.GetServices<IDeviceSessionHandler>().Where(x => x.AutomationActions.Count > 0))
            {
                var devices = await _deviceRepository.GetAllDeviceNameAndIdAsync(handler.DeviceCategory);

                availableActions.AddRange(devices
                    .Where(x => x.PairStatus == DevicePairStatus.Paired)
                    .SelectMany(device => handler.AutomationActions.Select(actionType => new AutomationActionDto
                    {
                        ActionType = actionType,
                        TargetDeviceId = device.Id,
                        TargetDeviceName = device.Name
                    })));
            }

            return availableActions;
        }

        private async Task<bool> ChangeAsync(Guid deviceId, Func<Task<bool>> change)
        {
            await _changeLock.WaitAsync();

            try
            {
                if (!await change())
                {
                    return false;
                }
            }
            finally
            {
                _changeLock.Release();
            }

            Notify(OnAutomationChanged, deviceId);

            return true;
        }

        private async Task RunAsync(AutomationRunDto run)
        {
            var stoppingToken = _hostApplicationLifetime.ApplicationStopping;

            try
            {
                foreach (var action in run.Actions)
                {
                    run = UpdateRun(run with { CurrentActionId = action.Id });

                    await ExecuteActionAsync(run, action);

                    run = UpdateRun(run with { CurrentActionId = null, CompletedActionIds = [.. run.CompletedActionIds, action.Id] });
                }

                await Task.Delay(_finishedRunVisibleDuration, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The {Event} automation of device {DeviceId} failed", run.Event, run.DeviceId);
            }
            finally
            {
                _runs.TryRemove(new AutomationRunKey(run.DeviceId, run.Event), out _);
                Notify(OnRunChanged, run.DeviceId);
            }
        }

        private async Task ExecuteActionAsync(AutomationRunDto run, AutomationActionDto action)
        {
            var handler = await GetHandlerAsync(action.TargetDeviceId);

            if (handler?.AutomationActions.Contains(action.ActionType) != true)
            {
                _logger.LogWarning("Device {DeviceId}, {Event}: device {TargetDeviceId} cannot carry out {ActionType}", run.DeviceId, run.Event, action.TargetDeviceId, action.ActionType);

                return;
            }

            if (!_deviceCommandDispatcher.TryEnqueueCommand(action.TargetDeviceId, (byte)action.ActionType))
            {
                _logger.LogWarning("Device {DeviceId}, {Event}: device {TargetDeviceId} is not connected, {ActionType} was not sent", run.DeviceId, run.Event, action.TargetDeviceId, action.ActionType);
            }
        }

        private AutomationRunDto UpdateRun(AutomationRunDto run)
        {
            _runs[new AutomationRunKey(run.DeviceId, run.Event)] = run;
            Notify(OnRunChanged, run.DeviceId);

            return run;
        }

        private void Notify(Action<Guid>? handlers, Guid deviceId)
        {
            foreach (var handler in handlers?.GetInvocationList().Cast<Action<Guid>>() ?? [])
            {
                try
                {
                    handler(deviceId);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Automation handler failed for device {DeviceId}", deviceId);
                }
            }
        }
    }
}
