using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    [Index(nameof(RemoteStorageTargetId), nameof(TimestampUtc))]
    public class RemoteStorageSyncSample
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid RemoteStorageTargetId { get; set; }

        [ForeignKey(nameof(RemoteStorageTargetId))]
        public RemoteStorageTarget RemoteStorageTarget { get; set; } = null!;

        public DateTime TimestampUtc { get; set; }

        public double LoadPercent { get; set; }

        public int PendingChunkCount { get; set; }
    }
}
