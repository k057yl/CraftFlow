using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTelegramBinding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsTelegramNotificationsEnabled",
                schema: "identity",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<long>(
                name: "TelegramChatId",
                schema: "identity",
                table: "users",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TelegramLinkToken",
                schema: "identity",
                table: "users",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TelegramLinkTokenExpiresAtUtc",
                schema: "identity",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TelegramLinkedAtUtc",
                schema: "identity",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TelegramUsername",
                schema: "identity",
                table: "users",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_USERS_TELEGRAM_CHAT_ID",
                schema: "identity",
                table: "users",
                column: "TelegramChatId",
                unique: true,
                filter: "\"TelegramChatId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_USERS_TELEGRAM_LINK_TOKEN",
                schema: "identity",
                table: "users",
                column: "TelegramLinkToken",
                filter: "\"TelegramLinkToken\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_USERS_TELEGRAM_CHAT_ID",
                schema: "identity",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_USERS_TELEGRAM_LINK_TOKEN",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "IsTelegramNotificationsEnabled",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TelegramChatId",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TelegramLinkToken",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TelegramLinkTokenExpiresAtUtc",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TelegramLinkedAtUtc",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TelegramUsername",
                schema: "identity",
                table: "users");
        }
    }
}
