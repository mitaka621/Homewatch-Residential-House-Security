using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.AutomationDtos
{
    public class AutomationActionDto
    {
        public Guid Id { get; set; }

        public AutomationEvent Event { get; set; }

        public AutomationActionType ActionType { get; set; }

        public Guid TargetDeviceId { get; set; }

        public string? TargetDeviceName { get; set; }
    }
}
