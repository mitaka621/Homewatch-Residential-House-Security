namespace Homewatch.Contracts.Dtos.RemoteStorageDtos
{
    public class RemoteStorageSyncSampleDto
    {
        public Guid TargetId { get; init; }

        public DateTime TimestampUtc { get; init; }

        public double LoadPercent { get; init; }

        public int PendingChunkCount { get; init; }
    }
}
