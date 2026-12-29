using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerTiersAndPreOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DesiredDeliveryDate",
                schema: "sales",
                table: "sales_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                schema: "sales",
                table: "sales_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "StockLotId",
                schema: "sales",
                table: "sales_order_items",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<decimal>(
                name: "FulfilledQuantity",
                schema: "sales",
                table: "sales_order_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductId",
                schema: "sales",
                table: "sales_order_items",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "Channel",
                schema: "sales",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "PaymentTerms",
                schema: "sales",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<int>(
                name: "Tier",
                schema: "sales",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 2);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DesiredDeliveryDate",
                schema: "sales",
                table: "sales_orders");

            migrationBuilder.DropColumn(
                name: "Notes",
                schema: "sales",
                table: "sales_orders");

            migrationBuilder.DropColumn(
                name: "FulfilledQuantity",
                schema: "sales",
                table: "sales_order_items");

            migrationBuilder.DropColumn(
                name: "ProductId",
                schema: "sales",
                table: "sales_order_items");

            migrationBuilder.DropColumn(
                name: "Channel",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "PaymentTerms",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Tier",
                schema: "sales",
                table: "customers");

            migrationBuilder.AlterColumn<Guid>(
                name: "StockLotId",
                schema: "sales",
                table: "sales_order_items",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
