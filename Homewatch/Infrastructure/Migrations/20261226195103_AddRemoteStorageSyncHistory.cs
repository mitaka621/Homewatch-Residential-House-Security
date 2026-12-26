using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRemoteStorageSyncHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RemoteStorageSyncSamples",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RemoteStorageTargetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimestampUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LoadPercent = table.Column<double>(type: "float", nullable: false),
                    PendingChunkCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RemoteStorageSyncSamples", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RemoteStorageSyncSamples_RemoteStorageTargets_RemoteStorageTargetId",
                        column: x => x.RemoteStorageTargetId,
                        principalTable: "RemoteStorageTargets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RemoteStorageSyncSamples_RemoteStorageTargetId_TimestampUtc",
                table: "RemoteStorageSyncSamples",
                columns: new[] { "RemoteStorageTargetId", "TimestampUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RemoteStorageSyncSamples");
        }
    }
}
