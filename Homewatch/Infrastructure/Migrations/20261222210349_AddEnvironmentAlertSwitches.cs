using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homewatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEnvironmentAlertSwitches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AreCarbonDioxideAlertsEnabled",
                table: "EnvironmentSensorConfigurations",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AreHumidityAlertsEnabled",
                table: "EnvironmentSensorConfigurations",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AreNitrogenOxideAlertsEnabled",
                table: "EnvironmentSensorConfigurations",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AreParticleMassPm10AlertsEnabled",
                table: "EnvironmentSensorConfigurations",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AreParticleMassPm2p5AlertsEnabled",
                table: "EnvironmentSensorConfigurations",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AreTemperatureAlertsEnabled",
                table: "EnvironmentSensorConfigurations",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AreVolatileOrganicCompoundAlertsEnabled",
                table: "EnvironmentSensorConfigurations",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AreCarbonDioxideAlertsEnabled",
                table: "EnvironmentSensorConfigurations");

            migrationBuilder.DropColumn(
                name: "AreHumidityAlertsEnabled",
                table: "EnvironmentSensorConfigurations");

            migrationBuilder.DropColumn(
                name: "AreNitrogenOxideAlertsEnabled",
                table: "EnvironmentSensorConfigurations");

            migrationBuilder.DropColumn(
                name: "AreParticleMassPm10AlertsEnabled",
                table: "EnvironmentSensorConfigurations");

            migrationBuilder.DropColumn(
                name: "AreParticleMassPm2p5AlertsEnabled",
                table: "EnvironmentSensorConfigurations");

            migrationBuilder.DropColumn(
                name: "AreTemperatureAlertsEnabled",
                table: "EnvironmentSensorConfigurations");

            migrationBuilder.DropColumn(
                name: "AreVolatileOrganicCompoundAlertsEnabled",
                table: "EnvironmentSensorConfigurations");
        }
    }
}
