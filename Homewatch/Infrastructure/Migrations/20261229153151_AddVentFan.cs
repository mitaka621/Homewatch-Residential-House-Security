using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVentFan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VentFanConfigurations",
                columns: table => new
                {
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FanType = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentFanConfigurations", x => x.DeviceId);
                    table.ForeignKey(
                        name: "FK_VentFanConfigurations_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VentFanGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartTemperatureCelsius = table.Column<double>(type: "float", nullable: false),
                    StopTemperatureCelsius = table.Column<double>(type: "float", nullable: false),
                    IsVentilating = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentFanGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VentFanTelemetry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoggedTimeUTC = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UptimeSeconds = table.Column<long>(type: "bigint", nullable: false),
                    DoorState = table.Column<int>(type: "int", nullable: false),
                    IsDoorPositionAbnormal = table.Column<bool>(type: "bit", nullable: false),
                    IsLimitSwitchEngaged = table.Column<bool>(type: "bit", nullable: false),
                    IsFanRunning = table.Column<bool>(type: "bit", nullable: false),
                    IsFanJammed = table.Column<bool>(type: "bit", nullable: false),
                    FanRevolutionsPerMinute = table.Column<int>(type: "int", nullable: false),
                    TemperatureCelsius = table.Column<double>(type: "float", nullable: true),
                    IsAlarmSounding = table.Column<bool>(type: "bit", nullable: false),
                    IsControlledLocally = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentFanTelemetry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VentFanTelemetry_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VentFanGroupMembers",
                columns: table => new
                {
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentFanGroupMembers", x => x.DeviceId);
                    table.ForeignKey(
                        name: "FK_VentFanGroupMembers_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VentFanGroupMembers_VentFanGroups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "VentFanGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("7068fa7f-2d54-460b-9f22-4d81068eb6d1"),
                column: "Attributes",
                value: 12);

            migrationBuilder.Sql("UPDATE [DeviceCategorySettings] SET [ExpectedCommunicationPeriod] = 1 WHERE [DeviceCategory] = 4 AND [ExpectedCommunicationPeriod] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_VentFanGroupMembers_GroupId",
                table: "VentFanGroupMembers",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_VentFanTelemetry_DeviceId_LoggedTimeUTC",
                table: "VentFanTelemetry",
                columns: new[] { "DeviceId", "LoggedTimeUTC" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VentFanConfigurations");

            migrationBuilder.DropTable(
                name: "VentFanGroupMembers");

            migrationBuilder.DropTable(
                name: "VentFanTelemetry");

            migrationBuilder.DropTable(
                name: "VentFanGroups");

            migrationBuilder.UpdateData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("7068fa7f-2d54-460b-9f22-4d81068eb6d1"),
                column: "Attributes",
                value: 4);

            migrationBuilder.Sql("UPDATE [DeviceCategorySettings] SET [ExpectedCommunicationPeriod] = 0 WHERE [DeviceCategory] = 4 AND [ExpectedCommunicationPeriod] = 1");
        }
    }
}
