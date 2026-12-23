using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Catalog.Recipes.CreateRecipe;

public class CreateRecipeHandler : IRequestHandler<CreateRecipeCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;

    public CreateRecipeHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<Guid>> Handle(CreateRecipeCommand request, CancellationToken cancellationToken)
    {
        var recipe = Recipe.Create(
            request.ProductId,
            request.Name,
            request.TargetOutputQuantity,
            request.TargetModule,
            request.IsAgingRequired,
            request.DefaultMinAgingDays,
            request.TargetDurationMinutes,
            request.ReminderMinutesBeforeEnd,
            request.DefaultShelfLifeDays,
            request.DefaultOverheadPercentage,
            request.TechnologyNotes
        );

        foreach (var ingredient in request.Ingredients)
        {
            if (ingredient.ProductId.HasValue)
            {
                bool hasReverseCycle = await _dbContext.Recipes
                    .AnyAsync(r => r.ProductId == ingredient.ProductId.Value
                                && r.Ingredients.Any(i => i.ProductId == request.ProductId),
                        cancellationToken);

                if (hasReverseCycle)
                    return Result.Failure<Guid>(ErrorCodes.General.VALIDATION_ERROR);

                recipe.AddProductIngredient(ingredient.ProductId.Value, ingredient.Quantity);
            }
            else if (ingredient.RawMaterialId.HasValue)
            {
                recipe.AddIngredient(ingredient.RawMaterialId.Value, ingredient.Quantity);
            }
            else
            {
                return Result.Failure<Guid>(ErrorCodes.General.VALIDATION_ERROR);
            }
        }

        _dbContext.Recipes.Add(recipe);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(recipe.Id);
    }
}