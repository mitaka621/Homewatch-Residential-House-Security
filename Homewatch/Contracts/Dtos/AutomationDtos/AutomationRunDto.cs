using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Dtos.AutomationDtos
{
    public record AutomationRunDto
    {
        public required Guid DeviceId { get; init; }

        public required AutomationEvent Event { get; init; }

        public required IReadOnlyList<AutomationActionDto> Actions { get; init; }

        public Guid? CurrentActionId { get; init; }

        public IReadOnlyList<Guid> CompletedActionIds { get; init; } = [];
    }
}
