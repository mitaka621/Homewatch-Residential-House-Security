using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.AutomationDtos
{
    public class DeviceAutomationDto
    {
        public bool IsEnabled { get; set; }

        public IReadOnlyList<AutomationEvent> Events { get; set; } = [];

        public List<AutomationActionDto> Actions { get; set; } = [];

        public List<AutomationActionDto> AvailableActions { get; set; } = [];
    }
}
