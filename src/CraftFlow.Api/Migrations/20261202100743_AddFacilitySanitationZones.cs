using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFacilitySanitationZones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FacilityZones",
                schema: "sanitation",
                table: "sanitation_tasks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FacilityZones",
                schema: "sanitation",
                table: "sanitation_rules",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FacilityZones",
                schema: "sanitation",
                table: "sanitation_logs",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FacilityZones",
                schema: "sanitation",
                table: "sanitation_tasks");

            migrationBuilder.DropColumn(
                name: "FacilityZones",
                schema: "sanitation",
                table: "sanitation_rules");

            migrationBuilder.DropColumn(
                name: "FacilityZones",
                schema: "sanitation",
                table: "sanitation_logs");
        }
    }
}
