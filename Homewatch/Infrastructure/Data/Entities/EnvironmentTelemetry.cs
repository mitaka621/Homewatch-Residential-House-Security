using Homewatch.Contracts.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Homewatch.Infrastructure.Data.Entities
{
    [Index(nameof(DeviceId), nameof(LoggedTimeUTC))]
    public class EnvironmentTelemetry
    {
        [Key]
        public Guid Id { get; set; }

        public Guid DeviceId { get; set; }
        [ForeignKey(nameof(DeviceId))]
        public Device Device { get; set; } = null!;

        public DateTime LoggedTimeUTC { get; set; }

        public long UptimeSeconds { get; set; }

        public bool IsCarbonDioxideSensorAvailable { get; set; }

        public bool IsParticleSensorAvailable { get; set; }

        public bool IsUsingBackupTemperature { get; set; }

        public EnvironmentSensorFaults Faults { get; set; }

        public EnvironmentAlerts ActiveAlerts { get; set; }

        public double? CarbonDioxidePartsPerMillion { get; set; }

        public double? TemperatureCelsius { get; set; }

        public double? HumidityPercent { get; set; }

        public double? ParticleMassPm1 { get; set; }

        public double? ParticleMassPm2p5 { get; set; }

        public double? ParticleMassPm4 { get; set; }

        public double? ParticleMassPm10 { get; set; }

        public double? ParticleCountPm0p5 { get; set; }

        public double? ParticleCountPm1 { get; set; }

        public double? ParticleCountPm2p5 { get; set; }

        public double? ParticleCountPm4 { get; set; }

        public double? ParticleCountPm10 { get; set; }

        public double? TypicalParticleSizeMicrometers { get; set; }

        public double? VolatileOrganicCompoundIndex { get; set; }

        public double? NitrogenOxideIndex { get; set; }
    }
}
