namespace Homewatch.Contracts.Dtos.SmokeAlarmDetectorDtos
{
    public record SmokeAlarmTestDto
    {
        public required IReadOnlyDictionary<Guid, DateTime?> PassedTimes { get; init; }

        public required DateTime TimesOutAt { get; init; }

        public DateTime? EndedAt { get; init; }

        public bool IsRunning => EndedAt == null;

        public int PassedCount => PassedTimes.Values.Count(x => x != null);
    }
}
