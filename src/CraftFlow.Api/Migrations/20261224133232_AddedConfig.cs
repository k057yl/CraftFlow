using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddedConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_recipes_products_ProductId",
                schema: "catalog",
                table: "recipes");

            migrationBuilder.DropIndex(
                name: "IX_recipes_ProductId",
                schema: "catalog",
                table: "recipes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_recipes_ProductId",
                schema: "catalog",
                table: "recipes",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_recipes_products_ProductId",
                schema: "catalog",
                table: "recipes",
                column: "ProductId",
                principalSchema: "catalog",
                principalTable: "products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
