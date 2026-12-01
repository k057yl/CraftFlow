using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTelegramBatchNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.AddColumn<string>(
                name: "TelegramLanguageCode",
                schema: "identity",
                table: "users",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPreCompletionNotified",
                schema: "cheese_making",
                table: "cheese_batches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ResponsibleUserId",
                schema: "cheese_making",
                table: "cheese_batches",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches",
                columns: new[] { "TenantId", "State", "IsPreCompletionNotified", "IsTelegramNotified", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.DropColumn(
                name: "TelegramLanguageCode",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "IsPreCompletionNotified",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.DropColumn(
                name: "ResponsibleUserId",
                schema: "cheese_making",
                table: "cheese_batches");

            migrationBuilder.CreateIndex(
                name: "IX_CHEESE_BATCHES_TIMER_MONITORING",
                schema: "cheese_making",
                table: "cheese_batches",
                columns: new[] { "TenantId", "State", "IsTelegramNotified", "StartedAt" });
        }
    }
}
