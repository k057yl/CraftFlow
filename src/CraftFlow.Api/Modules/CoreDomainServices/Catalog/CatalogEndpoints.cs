using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Products.CreateProduct;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Products.DeleteProduct;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Products.GetProducts;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.RawMaterials.CreateRawMaterial;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.RawMaterials.DeleteRawMaterial;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.RawMaterials.GetRawMaterials;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Recipes.CreateRecipe;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Recipes.DeleteRecipe;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Recipes.GetRecipes;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.UnitsOfMeasure;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.UnitsOfMeasure.SeedUnitsOfMeasure;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Enums;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("")
            .WithTags("Catalog")
            .RequireAuthorization();

        // --- COMMANDS (CREATE) ---
        group.MapPost(ApiEndpoints.Catalog.RAW_MATERIALS, async (CreateRawMaterialCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Catalog.PRODUCTS, async (CreateProductCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Catalog.RECIPES, async (CreateRecipeCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Catalog.UOM}/seed", async (SeedUnitsOfMeasureCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        // --- COMMANDS (DELETE) ---
        group.MapDelete($"{ApiEndpoints.Catalog.RAW_MATERIALS}/{{id:guid}}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteRawMaterialCommand(id), ct)).ToHttpResult(noContent: true));

        group.MapDelete($"{ApiEndpoints.Catalog.PRODUCTS}/{{id:guid}}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteProductCommand(id), ct)).ToHttpResult(noContent: true));

        group.MapDelete($"{ApiEndpoints.Catalog.RECIPES}/{{id:guid}}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteRecipeCommand(id), ct)).ToHttpResult(noContent: true));

        // --- QUERIES ---
        group.MapGet(ApiEndpoints.Catalog.UOM, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetUnitsOfMeasureQuery(), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Catalog.RAW_MATERIALS, async (bool includeArchived, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetRawMaterialsQuery(includeArchived), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Catalog.PRODUCTS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetProductsQuery(), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Catalog.RECIPES, async (bool includeArchived, AppModule? module, bool? isSemiFinished, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetRecipesQuery(includeArchived, module, isSemiFinished), ct)).ToHttpResult());
    }
}