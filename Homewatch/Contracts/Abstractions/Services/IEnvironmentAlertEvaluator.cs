using Homewatch.Contracts.Dtos.EnvironmentSensorDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IEnvironmentAlertEvaluator
    {
        int RequiredConsecutiveReadings { get; }

        bool IsAlertEnabled(EnvironmentAlerts alert, EnvironmentSensorConfigurationDto config);

        EnvironmentAlerts Evaluate(EnvironmentSensorPayloadDto current, IReadOnlyList<EnvironmentSensorPayloadDto> previousNewestFirst, EnvironmentSensorConfigurationDto config);
    }
}
