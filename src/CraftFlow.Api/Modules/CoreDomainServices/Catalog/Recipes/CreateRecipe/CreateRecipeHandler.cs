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

        var productIngredientIds = request.Ingredients
            .Where(i => i.ProductId.HasValue)
            .Select(i => i.ProductId!.Value)
            .Distinct()
            .ToList();

        if (productIngredientIds.Count > 0)
        {
            var validSemiFinishedCount = await _dbContext.Products
                .AsNoTracking()
                .CountAsync(p => productIngredientIds.Contains(p.Id) && p.IsSemiFinished, cancellationToken);

            if (validSemiFinishedCount != productIngredientIds.Count)
                return Result.Failure<Guid>(ErrorCodes.General.VALIDATION_ERROR);

            if (await HasRecipeCycleAsync(request.ProductId, productIngredientIds, cancellationToken))
                return Result.Failure<Guid>(ErrorCodes.General.VALIDATION_ERROR);
        }

        foreach (var ingredient in request.Ingredients)
        {
            if (ingredient.ProductId.HasValue)
            {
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

    private async Task<bool> HasRecipeCycleAsync(
        Guid targetProductId,
        IReadOnlyCollection<Guid> ingredientProductIds,
        CancellationToken cancellationToken)
    {
        if (ingredientProductIds.Contains(targetProductId))
            return true;

        var edges = await _dbContext.Recipes
            .AsNoTracking()
            .SelectMany(r => r.Ingredients
                .Where(i => i.ProductId.HasValue)
                .Select(i => new { ParentId = r.ProductId, ChildId = i.ProductId!.Value }))
            .ToListAsync(cancellationToken);

        var adjacency = edges
            .GroupBy(e => e.ParentId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ChildId).Distinct().ToList());

        var visited = new HashSet<Guid>();
        var queue = new Queue<Guid>(ingredientProductIds);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == targetProductId)
                return true;

            if (!visited.Add(current))
                continue;

            if (adjacency.TryGetValue(current, out var children))
            {
                foreach (var child in children)
                {
                    if (!visited.Contains(child))
                        queue.Enqueue(child);
                }
            }
        }

        return false;
    }
}