using Homewatch.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    [Index(nameof(PairStatus))]
    public class Device
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid DeviceTypeId { get; set; }
        [ForeignKey(nameof(DeviceTypeId))]
        public DeviceType DeviceType { get; set; } = null!;

        [MaxLength(100)]
        public string? Name { get; set; }

        [MaxLength(20)]
        public string? Ipv4Address { get; set; }

        [Required]
        public DevicePairStatus PairStatus { get; set; }

        public bool IsAutomationEnabled { get; set; } = true;

        [Required]
        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [MaxLength(2000)]
        public string? SessionToken { get; set; }

        public DateTime? SessionTokenExpirationDate { get; set; }

        [MaxLength(100)]
        public string? FirmwareVersion { get; set; }

        [Required]
        [MaxLength(2000)]
        public required string PublicKey { get; set; }

        [Required]
        [MaxLength(2000)]
        public required string Fingerprint { get; set; }

        public List<PreprovisionAttempt> PreprovisionAttempts { get; set; } = new();

        public CameraConfiguration? CameraConfiguration { get; set; }

        public List<SmokeAlarmTelemetry>? SmokeAlarmTelemetries { get; set; }

        public List<WaterLeakTelemetry>? WaterLeakTelemetries { get; set; }

        public List<EnvironmentTelemetry>? EnvironmentTelemetries { get; set; }

        public List<VentFanTelemetry>? VentFanTelemetries { get; set; }
    }
}
