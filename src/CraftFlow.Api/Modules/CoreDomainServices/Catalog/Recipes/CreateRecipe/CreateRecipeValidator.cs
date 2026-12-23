using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Recipes.CreateRecipe;

public class CreateRecipeValidator : AbstractValidator<CreateRecipeCommand>
{
    private const int MAX_RECIPE_NAME_LENGTH = 200;

    public CreateRecipeValidator(AppDbContext dbContext)
    {
        RuleFor(x => x.ProductId)
            .NotEmpty()
            .MustAsync(async (productId, ct) =>
                await dbContext.Products.AnyAsync(p => p.Id == productId, ct))
            .WithErrorCode(ErrorCodes.General.NOT_FOUND);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(MAX_RECIPE_NAME_LENGTH);

        RuleFor(x => x.TargetOutputQuantity)
            .GreaterThan(0);

        RuleFor(x => x.Ingredients)
            .NotEmpty()
            .MustAsync(async (ingredients, ct) =>
            {
                if (ingredients == null || ingredients.Count == 0) return false;

                var rawMaterialIds = ingredients
                    .Where(i => i.RawMaterialId.HasValue && i.RawMaterialId.Value != Guid.Empty)
                    .Select(i => i.RawMaterialId!.Value)
                    .Distinct()
                    .ToList();

                var productIds = ingredients
                    .Where(i => i.ProductId.HasValue && i.ProductId.Value != Guid.Empty)
                    .Select(i => i.ProductId!.Value)
                    .Distinct()
                    .ToList();

                if (rawMaterialIds.Count > 0)
                {
                    var rawCount = await dbContext.RawMaterials
                        .CountAsync(r => rawMaterialIds.Contains(r.Id), ct);

                    if (rawCount != rawMaterialIds.Count)
                        return false;
                }

                if (productIds.Count > 0)
                {
                    var semiFinishedCount = await dbContext.Products
                        .CountAsync(p => productIds.Contains(p.Id) && p.IsSemiFinished, ct);

                    if (semiFinishedCount != productIds.Count)
                        return false;
                }

                return rawMaterialIds.Count + productIds.Count > 0;
            })
            .WithErrorCode(ErrorCodes.General.NOT_FOUND);

        RuleForEach(x => x.Ingredients).ChildRules(ingredient =>
        {
            ingredient.RuleFor(i => i)
                .Must(i =>
                {
                    bool hasRaw = i.RawMaterialId.HasValue && i.RawMaterialId.Value != Guid.Empty;
                    bool hasProd = i.ProductId.HasValue && i.ProductId.Value != Guid.Empty;
                    return hasRaw ^ hasProd;
                })
                .WithErrorCode(ErrorCodes.General.VALIDATION_ERROR);

            ingredient.RuleFor(i => i.Quantity).GreaterThan(0);
        });
    }
}