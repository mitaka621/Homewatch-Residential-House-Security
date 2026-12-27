using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceCategorySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Attributes",
                table: "DeviceTypes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "MainBoard",
                table: "DeviceTypes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UnresponsiveSince",
                table: "Devices",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DeviceCategorySettings",
                columns: table => new
                {
                    DeviceCategory = table.Column<int>(type: "int", nullable: false),
                    ExpectedCommunicationPeriod = table.Column<int>(type: "int", nullable: false),
                    MissedCommunicationAction = table.Column<int>(type: "int", nullable: false),
                    TelemetryRetention = table.Column<int>(type: "int", nullable: false),
                    PreviewVideoName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PreviewVideoUpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceCategorySettings", x => x.DeviceCategory);
                });

            migrationBuilder.InsertData(
                table: "DeviceCategorySettings",
                columns: new[] { "DeviceCategory", "ExpectedCommunicationPeriod", "MissedCommunicationAction", "PreviewVideoName", "PreviewVideoUpdatedAt", "TelemetryRetention" },
                values: new object[,]
                {
                    { 0, 1, 0, null, null, 8 },
                    { 1, 9, 0, null, null, 8 },
                    { 2, 9, 0, null, null, 8 },
                    { 3, 1, 0, "environment-sensor.webm", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), 8 },
                    { 4, 0, 0, "vent-fan.webm", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), 8 }
                });

            migrationBuilder.InsertData(
                table: "DeviceTypes",
                columns: new[] { "Id", "Attributes", "Description", "DeviceCategory", "IconName", "IconUpdatedAt", "MainBoard", "Name" },
                values: new object[,]
                {
                    { new Guid("2b6e8ce5-b91c-489c-89a8-08df24a1ffad"), 1, "Mock camera, which streams the videos from a list of mp4 files through the mock client.", 0, "camera.svg", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), null, "Camera Mock" },
                    { new Guid("4e652a6c-6b7e-4d88-dfb5-08df5f9e2100"), 2, "Detects water along a sensing rope and alerts the server right away. Sends a health report every 24 hours.", 2, "water-leak.svg", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), "ESP32-S3 Super Mini", "Water Leak Detector" },
                    { new Guid("520fd1ac-d582-4f36-781f-08df24923dd8"), 24, "Camera with lid, movement and rotation detection. If tampering is detected, the alarm sounds.", 0, "camera.svg", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Freenove ESP32-S3 WROOM", "ESP32-S3 With Tamper Protection" },
                    { new Guid("7068fa7f-2d54-460b-9f22-4d81068eb6d1"), 4, "Ventilates the room with a fan behind a motorized door.", 4, "vent-fan.png", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), "ESP32 DevKit", "Vent Fan" },
                    { new Guid("735222f1-daba-4d61-2ba9-08df606d416c"), 8, "Measures temperature, humidity, carbon dioxide, fine particles, volatile organic compounds and nitrogen oxides.", 3, "environment-sensor.png", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), "ESP32-S3 Super Mini", "Environment Sensor" },
                    { new Guid("a6cd3578-acd5-4354-1901-08df053f58df"), 2, "Listens to a regular smoke detector and alerts the server when it sounds. Sends a health report every 24 hours.", 1, "smoke-alarm.svg", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc), "ESP32-S3 Super Mini", "Smoke Alarm Detector" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeviceCategorySettings");

            migrationBuilder.DeleteData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("2b6e8ce5-b91c-489c-89a8-08df24a1ffad"));

            migrationBuilder.DeleteData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("4e652a6c-6b7e-4d88-dfb5-08df5f9e2100"));

            migrationBuilder.DeleteData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("520fd1ac-d582-4f36-781f-08df24923dd8"));

            migrationBuilder.DeleteData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("7068fa7f-2d54-460b-9f22-4d81068eb6d1"));

            migrationBuilder.DeleteData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("735222f1-daba-4d61-2ba9-08df606d416c"));

            migrationBuilder.DeleteData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("a6cd3578-acd5-4354-1901-08df053f58df"));

            migrationBuilder.DropColumn(
                name: "Attributes",
                table: "DeviceTypes");

            migrationBuilder.DropColumn(
                name: "MainBoard",
                table: "DeviceTypes");

            migrationBuilder.DropColumn(
                name: "UnresponsiveSince",
                table: "Devices");
        }
    }
}
