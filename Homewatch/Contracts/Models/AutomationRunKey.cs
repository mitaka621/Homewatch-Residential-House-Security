using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Models
{
    public readonly record struct AutomationRunKey(Guid DeviceId, AutomationEvent Event);
}
