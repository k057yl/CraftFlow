using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCounterpartyLimitsAndBlocking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SUPPLIERS_TENANT_NAME",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropIndex(
                name: "IX_SUPPLIERS_TENANT_TAX_ID",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.AddColumn<int>(
                name: "BlockMode",
                schema: "purchasing",
                table: "suppliers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "BlockReason",
                schema: "purchasing",
                table: "suppliers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CreditLimit",
                schema: "purchasing",
                table: "suppliers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DebtAmount",
                schema: "purchasing",
                table: "suppliers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "MaxOpenInvoices",
                schema: "purchasing",
                table: "suppliers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OpenInvoicesCount",
                schema: "purchasing",
                table: "suppliers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PaymentTerms",
                schema: "purchasing",
                table: "suppliers",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<int>(
                name: "BlockMode",
                schema: "sales",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "BlockReason",
                schema: "sales",
                table: "customers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CreditLimit",
                schema: "sales",
                table: "customers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DebtAmount",
                schema: "sales",
                table: "customers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "MaxOpenInvoices",
                schema: "sales",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OpenInvoicesCount",
                schema: "sales",
                table: "customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BlockMode",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "BlockReason",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "CreditLimit",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "DebtAmount",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "MaxOpenInvoices",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "OpenInvoicesCount",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "PaymentTerms",
                schema: "purchasing",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "BlockMode",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "BlockReason",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "CreditLimit",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "DebtAmount",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "MaxOpenInvoices",
                schema: "sales",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "OpenInvoicesCount",
                schema: "sales",
                table: "customers");

            migrationBuilder.CreateIndex(
                name: "IX_SUPPLIERS_TENANT_NAME",
                schema: "purchasing",
                table: "suppliers",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SUPPLIERS_TENANT_TAX_ID",
                schema: "purchasing",
                table: "suppliers",
                columns: new[] { "TenantId", "TaxId" },
                filter: "\"TaxId\" IS NOT NULL");
        }
    }
}
