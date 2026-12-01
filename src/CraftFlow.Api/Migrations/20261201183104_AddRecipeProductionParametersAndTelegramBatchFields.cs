using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipeProductionParametersAndTelegramBatchFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "TargetDurationMinutes",
                schema: "catalog",
                table: "recipes",
                type: "integer",
                nullable: false,
                defaultValue: 180,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<decimal>(
                name: "DefaultOverheadPercentage",
                schema: "catalog",
                table: "recipes",
                type: "numeric(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DefaultShelfLifeDays",
                schema: "catalog",
                table: "recipes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReminderMinutesBeforeEnd",
                schema: "catalog",
                table: "recipes",
                type: "integer",
                nullable: false,
                defaultValue: 15);

            migrationBuilder.AddColumn<string>(
                name: "TechnologyNotes",
                schema: "catalog",
                table: "recipes",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefaultOverheadPercentage",
                schema: "catalog",
                table: "recipes");

            migrationBuilder.DropColumn(
                name: "DefaultShelfLifeDays",
                schema: "catalog",
                table: "recipes");

            migrationBuilder.DropColumn(
                name: "ReminderMinutesBeforeEnd",
                schema: "catalog",
                table: "recipes");

            migrationBuilder.DropColumn(
                name: "TechnologyNotes",
                schema: "catalog",
                table: "recipes");

            migrationBuilder.AlterColumn<int>(
                name: "TargetDurationMinutes",
                schema: "catalog",
                table: "recipes",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 180);
        }
    }
}
