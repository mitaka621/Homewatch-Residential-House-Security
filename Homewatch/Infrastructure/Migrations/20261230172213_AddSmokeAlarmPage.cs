using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSmokeAlarmPage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsTest",
                table: "SmokeAlarmTelemetry",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastTestedAt",
                table: "SmokeAlarmDetectorConfigurations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TestInterval",
                table: "SmokeAlarmDetectorConfigurations",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<DateTime>(
                name: "TestReminderSentAt",
                table: "SmokeAlarmDetectorConfigurations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAutomationEnabled",
                table: "Devices",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "AutomationActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Event = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<int>(type: "int", nullable: false),
                    TargetDeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomationActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutomationActions_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AutomationActions_Devices_TargetDeviceId",
                        column: x => x.TargetDeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SmokeAlarmEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LoggedTimeUTC = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EventType = table.Column<int>(type: "int", nullable: false),
                    SoundedAlarmCount = table.Column<int>(type: "int", nullable: true),
                    TestedAlarmCount = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmokeAlarmEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmokeAlarmEvents_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("UPDATE DeviceCategorySettings SET TelemetryRetention = 9 WHERE DeviceCategory = 1 AND TelemetryRetention = 8");

            migrationBuilder.CreateIndex(
                name: "IX_AutomationActions_DeviceId",
                table: "AutomationActions",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomationActions_TargetDeviceId",
                table: "AutomationActions",
                column: "TargetDeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_SmokeAlarmEvents_DeviceId_EventType_LoggedTimeUTC",
                table: "SmokeAlarmEvents",
                columns: new[] { "DeviceId", "EventType", "LoggedTimeUTC" });

            migrationBuilder.CreateIndex(
                name: "IX_SmokeAlarmEvents_LoggedTimeUTC",
                table: "SmokeAlarmEvents",
                column: "LoggedTimeUTC");

            migrationBuilder.Sql("""
                WITH Reports AS (
                    SELECT DeviceId, LoggedTimeUTC, Event, LAG(Event, 1, 0) OVER (PARTITION BY DeviceId ORDER BY LoggedTimeUTC) AS PreviousEvent
                    FROM SmokeAlarmTelemetry
                )
                INSERT INTO SmokeAlarmEvents (Id, DeviceId, LoggedTimeUTC, EventType)
                SELECT NEWID(), DeviceId, LoggedTimeUTC, CASE WHEN Event = 1 THEN 0 ELSE 1 END
                FROM Reports
                WHERE (Event = 1 AND PreviousEvent <> 1) OR (Event <> 1 AND PreviousEvent = 1)
                UNION ALL
                SELECT NEWID(), DeviceId, MIN(LoggedTimeUTC), 2
                FROM Reports
                WHERE Event = 2
                GROUP BY DeviceId, CAST(LoggedTimeUTC AS date)
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AutomationActions");

            migrationBuilder.DropTable(
                name: "SmokeAlarmEvents");

            migrationBuilder.DropColumn(
                name: "IsTest",
                table: "SmokeAlarmTelemetry");

            migrationBuilder.DropColumn(
                name: "LastTestedAt",
                table: "SmokeAlarmDetectorConfigurations");

            migrationBuilder.DropColumn(
                name: "TestInterval",
                table: "SmokeAlarmDetectorConfigurations");

            migrationBuilder.DropColumn(
                name: "TestReminderSentAt",
                table: "SmokeAlarmDetectorConfigurations");

            migrationBuilder.DropColumn(
                name: "IsAutomationEnabled",
                table: "Devices");

            migrationBuilder.Sql("UPDATE DeviceCategorySettings SET TelemetryRetention = 8 WHERE DeviceCategory = 1 AND TelemetryRetention = 9");
        }
    }
}
