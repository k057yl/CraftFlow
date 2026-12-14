using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddProductionTelegramNotificationStages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.DropColumn(
                name: "IsPreCompletionNotified",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.DropColumn(
                name: "IsTelegramNotified",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.AddColumn<int>(
                name: "NotificationStage",
                schema: "fermentation",
                table: "fermentation_batches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ResponsibleUserId",
                schema: "fermentation",
                table: "fermentation_batches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TargetDurationMinutes",
                schema: "fermentation",
                table: "fermentation_batches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "NotificationStage",
                schema: "cheese_making",
                table: "cheese_batches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches",
                columns: new[] { "TenantId", "State", "NotificationStage", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.DropColumn(
                name: "NotificationStage",
                schema: "fermentation",
                table: "fermentation_batches");

            migrationBuilder.DropColumn(
                name: "ResponsibleUserId",
                schema: "fermentation",
                table: "fermentation_batches");

            migrationBuilder.DropColumn(
                name: "TargetDurationMinutes",
                schema: "fermentation",
                table: "fermentation_batches");

            migrationBuilder.DropColumn(
                name: "NotificationStage",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.AddColumn<bool>(
                name: "IsPreCompletionNotified",
                schema: "cheese_making",
                table: "cheese_batches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsTelegramNotified",
                schema: "cheese_making",
                table: "cheese_batches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches",
                columns: new[] { "TenantId", "State", "IsPreCompletionNotified", "IsTelegramNotified", "StartedAt" });
        }
    }
}
