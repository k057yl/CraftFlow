using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class ExpandCustomerProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                schema: "sales",
                table: "sales_orders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SubtotalAmount",
                schema: "sales",
                table: "sales_orders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPercentage",
                schema: "sales",
                table: "sales_order_items",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "DiscountSource",
                schema: "sales",
                table: "sales_order_items",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "NONE");

            migrationBuilder.AddColumn<decimal>(
                name: "LineTotalAmount",
                schema: "sales",
                table: "sales_order_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPercentage",
                schema: "catalog",
                table: "products",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SalesDiscountPolicyJson",
                schema: "identity",
                table: "organizations",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPerson",
                schema: "sales",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryAddress",
                schema: "sales",
                table: "customers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "sales",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalName",
                schema: "sales",
                table: "customers",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                schema: "sales",
                table: "customers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PersonalDiscountPercentage",
                schema: "sales",
                table: "customers",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "TaxId",
                schema: "sales",
                table: "customers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalSpentAmount",
                schema: "sales",
                table: "customers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "sales_promos",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DiscountPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_promos", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SALES_PROMOS_TENANT_ACTIVE_DATES",
                schema: "sales",
                table: "sales_promos",
                columns: new[] { "TenantId", "IsActive", "StartsAtUtc", "EndsAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sales_promos",
                schema: "sales");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                schema: "sales",
                table: "sales_orders");

            migrationBuilder.DropColumn(
                name: "SubtotalAmount",
                schema: "sales",
                table: "sales_orders");

            migrationBuilder.DropColumn(
                name: "DiscountPercentage",
                schema: "sales",
                table: "sales_order_items");

            migrationBuilder.DropColumn(
                name: "DiscountSource",
                schema: "sales",
                table: "sales_order_items");

            migrationBuilder.DropColumn(
                name: "LineTotalAmount",
                schema: "sales",
                table: "sales_order_items");

            migrationBuilder.DropColumn(
                name: "DiscountPercentage",
                schema: "catalog",
                table: "products");

            migrationBuilder.DropColumn(
                name: "SalesDiscountPolicyJson",
                schema: "identity",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "ContactPerson",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "DeliveryAddress",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Email",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "LegalName",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Notes",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "PersonalDiscountPercentage",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "TaxId",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "TotalSpentAmount",
                schema: "sales",
                table: "customers");
        }
    }
}
