using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSmokeAlarmIconAndPreviewVideo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "DeviceCategorySettings",
                keyColumn: "DeviceCategory",
                keyValue: 1,
                columns: new[] { "PreviewVideoName", "PreviewVideoUpdatedAt" },
                values: new object[] { "smoke-alarm.webm", new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("a6cd3578-acd5-4354-1901-08df053f58df"),
                columns: new[] { "IconName", "IconUpdatedAt" },
                values: new object[] { "smoke-alarm.png", new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "DeviceCategorySettings",
                keyColumn: "DeviceCategory",
                keyValue: 1,
                columns: new[] { "PreviewVideoName", "PreviewVideoUpdatedAt" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "DeviceTypes",
                keyColumn: "Id",
                keyValue: new Guid("a6cd3578-acd5-4354-1901-08df053f58df"),
                columns: new[] { "IconName", "IconUpdatedAt" },
                values: new object[] { "smoke-alarm.svg", new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Utc) });
        }
    }
}
