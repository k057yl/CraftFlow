using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CraftFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSemiFinishedProductsToRecipes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "RawMaterialId",
                schema: "catalog",
                table: "recipe_ingredients",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "ProductId",
                schema: "catalog",
                table: "recipe_ingredients",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSemiFinished",
                schema: "catalog",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_recipe_ingredients_ProductId",
                schema: "catalog",
                table: "recipe_ingredients",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_recipe_ingredients_products_ProductId",
                schema: "catalog",
                table: "recipe_ingredients",
                column: "ProductId",
                principalSchema: "catalog",
                principalTable: "products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_recipe_ingredients_products_ProductId",
                schema: "catalog",
                table: "recipe_ingredients");

            migrationBuilder.DropIndex(
                name: "IX_recipe_ingredients_ProductId",
                schema: "catalog",
                table: "recipe_ingredients");

            migrationBuilder.DropColumn(
                name: "ProductId",
                schema: "catalog",
                table: "recipe_ingredients");

            migrationBuilder.DropColumn(
                name: "IsSemiFinished",
                schema: "catalog",
                table: "products");

            migrationBuilder.AlterColumn<Guid>(
                name: "RawMaterialId",
                schema: "catalog",
                table: "recipe_ingredients",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
