using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWaterLeakDetector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WaterLeakDetectorConfigurations",
                columns: table => new
                {
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MinBatterySOCForAlert = table.Column<double>(type: "float", nullable: false),
                    ChargeSenseVoltageThreashold = table.Column<double>(type: "float", nullable: false),
                    MaxVoltageOverchargeWarning = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaterLeakDetectorConfigurations", x => x.DeviceId);
                    table.ForeignKey(
                        name: "FK_WaterLeakDetectorConfigurations_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WaterLeakTelemetry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoggedTimeUTC = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Event = table.Column<int>(type: "int", nullable: false),
                    BatteryStateOfChargePercent = table.Column<double>(type: "float", nullable: false),
                    BatteryVoltage = table.Column<double>(type: "float", nullable: false),
                    ChargeSenseVolts = table.Column<double>(type: "float", nullable: false),
                    IsCharging = table.Column<bool>(type: "bit", nullable: false),
                    IsLeakActive = table.Column<bool>(type: "bit", nullable: false),
                    BootCount = table.Column<int>(type: "int", nullable: false),
                    RopeResistanceKiloohms = table.Column<int>(type: "int", nullable: true),
                    RopeSenseMillivolts = table.Column<int>(type: "int", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaterLeakTelemetry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WaterLeakTelemetry_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WaterLeakTelemetry_DeviceId",
                table: "WaterLeakTelemetry",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_WaterLeakTelemetry_LoggedTimeUTC",
                table: "WaterLeakTelemetry",
                column: "LoggedTimeUTC");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WaterLeakDetectorConfigurations");

            migrationBuilder.DropTable(
                name: "WaterLeakTelemetry");
        }
    }
}
