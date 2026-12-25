using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEnvironmentSensor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnvironmentSensorConfigurations",
                columns: table => new
                {
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MinimumTemperatureCelsius = table.Column<double>(type: "float", nullable: false),
                    MaximumTemperatureCelsius = table.Column<double>(type: "float", nullable: false),
                    MinimumHumidityPercent = table.Column<double>(type: "float", nullable: false),
                    MaximumHumidityPercent = table.Column<double>(type: "float", nullable: false),
                    MaximumCarbonDioxidePartsPerMillion = table.Column<double>(type: "float", nullable: false),
                    MaximumParticleMassPm2p5 = table.Column<double>(type: "float", nullable: false),
                    MaximumParticleMassPm10 = table.Column<double>(type: "float", nullable: false),
                    MaximumVolatileOrganicCompoundIndex = table.Column<double>(type: "float", nullable: false),
                    MaximumNitrogenOxideIndex = table.Column<double>(type: "float", nullable: false),
                    FanCleaningIntervalDays = table.Column<int>(type: "int", nullable: false),
                    TemperatureOffsetCelsius = table.Column<double>(type: "float", nullable: false),
                    AltitudeMeters = table.Column<int>(type: "int", nullable: false),
                    IsAutomaticSelfCalibrationEnabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnvironmentSensorConfigurations", x => x.DeviceId);
                    table.ForeignKey(
                        name: "FK_EnvironmentSensorConfigurations_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EnvironmentTelemetry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoggedTimeUTC = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UptimeSeconds = table.Column<long>(type: "bigint", nullable: false),
                    IsCarbonDioxideSensorAvailable = table.Column<bool>(type: "bit", nullable: false),
                    IsParticleSensorAvailable = table.Column<bool>(type: "bit", nullable: false),
                    IsUsingBackupTemperature = table.Column<bool>(type: "bit", nullable: false),
                    Faults = table.Column<long>(type: "bigint", nullable: false),
                    ActiveAlerts = table.Column<int>(type: "int", nullable: false),
                    CarbonDioxidePartsPerMillion = table.Column<double>(type: "float", nullable: true),
                    TemperatureCelsius = table.Column<double>(type: "float", nullable: true),
                    HumidityPercent = table.Column<double>(type: "float", nullable: true),
                    ParticleMassPm1 = table.Column<double>(type: "float", nullable: true),
                    ParticleMassPm2p5 = table.Column<double>(type: "float", nullable: true),
                    ParticleMassPm4 = table.Column<double>(type: "float", nullable: true),
                    ParticleMassPm10 = table.Column<double>(type: "float", nullable: true),
                    ParticleCountPm0p5 = table.Column<double>(type: "float", nullable: true),
                    ParticleCountPm1 = table.Column<double>(type: "float", nullable: true),
                    ParticleCountPm2p5 = table.Column<double>(type: "float", nullable: true),
                    ParticleCountPm4 = table.Column<double>(type: "float", nullable: true),
                    ParticleCountPm10 = table.Column<double>(type: "float", nullable: true),
                    TypicalParticleSizeMicrometers = table.Column<double>(type: "float", nullable: true),
                    VolatileOrganicCompoundIndex = table.Column<double>(type: "float", nullable: true),
                    NitrogenOxideIndex = table.Column<double>(type: "float", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnvironmentTelemetry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnvironmentTelemetry_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnvironmentTelemetry_DeviceId_LoggedTimeUTC",
                table: "EnvironmentTelemetry",
                columns: new[] { "DeviceId", "LoggedTimeUTC" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EnvironmentSensorConfigurations");

            migrationBuilder.DropTable(
                name: "EnvironmentTelemetry");
        }
    }
}
