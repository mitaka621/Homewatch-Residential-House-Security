using Homewatch.Contracts.Abstractions.UnitOfWork;
using Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Repositories
{
    public interface ISmokeAlarmDetectorConfigurationRepository
    {
        Task AddDefaultSmokeAlarmConfigurationToDeviceAsync(Guid deviceId, IUnitOfWork? uow = null);

        Task<bool> SetLastTestedAtAsync(Guid deviceId, DateTime testedAt);

        Task<SmokeAlarmTestInterval> GetTestIntervalAsync();

        Task<bool> SetTestIntervalAsync(SmokeAlarmTestInterval testInterval);

        Task SetTestReminderSentAtAsync(DateTime? sentAt);

        Task<bool> UpdateConfigurationAsync(Guid deviceId, SmokeAlarmConfigurationDto configuration);

        Task<SmokeAlarmConfigurationDto?> GetSmokeAlarmConfigurationAsync(Guid deviceId);

        Task<int> CountDeviceConfigurationsAsync();

        Task<List<SmokeAlarmConfigurationDto>> GetAllConfigurationsAsync(params Guid[] deviceIds);
    }
}
