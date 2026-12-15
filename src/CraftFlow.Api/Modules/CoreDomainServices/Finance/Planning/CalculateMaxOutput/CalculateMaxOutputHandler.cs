using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Finance.Planning.CalculateMaxOutput;

public class CalculateMaxOutputHandler : IRequestHandler<CalculateMaxOutputQuery, Result<decimal>>
{
    private const decimal DEFAULT_CONVERSION_FACTOR = 1.0m;
    private const decimal ROUNDING_PRECISION_FACTOR = 100m;

    private readonly AppDbContext _dbContext;

    public CalculateMaxOutputHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<decimal>> Handle(CalculateMaxOutputQuery request, CancellationToken cancellationToken)
    {
        var recipe = await _dbContext.Recipes
            .AsNoTracking()
            .Include(r => r.Ingredients)
                .ThenInclude(i => i.RawMaterial)
                    .ThenInclude(rm => rm.UnitOfMeasure)
            .FirstOrDefaultAsync(r => r.Id == request.RecipeId, cancellationToken);

        if (recipe == null || recipe.TargetOutputQuantity <= 0 || recipe.Ingredients == null || !recipe.Ingredients.Any())
        {
            return Result.Success(0m);
        }

        var rawMaterialIds = recipe.Ingredients.Select(i => i.RawMaterialId).Distinct().ToList();

        var stockSums = await _dbContext.StockLots
            .AsNoTracking()
            .Where(s => s.WarehouseId == request.WarehouseId && rawMaterialIds.Contains(s.ItemId) && s.Quantity > 0)
            .GroupBy(s => s.ItemId)
            .Select(g => new { ItemId = g.Key, TotalQuantity = g.Sum(s => s.Quantity) })
            .ToDictionaryAsync(g => g.ItemId, g => g.TotalQuantity, cancellationToken);

        decimal maxPossibleMultiplier = decimal.MaxValue;

        foreach (var ingredient in recipe.Ingredients)
        {
            if (ingredient.Quantity <= 0m) continue;

            decimal conversionFactor = ingredient.RawMaterial?.UnitOfMeasure?.ConversionFactor ?? DEFAULT_CONVERSION_FACTOR;
            if (conversionFactor <= 0m) conversionFactor = DEFAULT_CONVERSION_FACTOR;

            decimal requiredInBaseUnits = ingredient.Quantity * conversionFactor;
            if (requiredInBaseUnits <= 0m) continue;

            if (!stockSums.TryGetValue(ingredient.RawMaterialId, out var totalAvailable) || totalAvailable <= 0m)
            {
                return Result.Success(0m);
            }

            decimal ingredientLimitMultiplier = totalAvailable / requiredInBaseUnits;

            if (ingredientLimitMultiplier < maxPossibleMultiplier)
            {
                maxPossibleMultiplier = ingredientLimitMultiplier;
            }
        }

        if (maxPossibleMultiplier == decimal.MaxValue)
        {
            return Result.Success(0m);
        }

        var maxPlannedOutput = Math.Floor(recipe.TargetOutputQuantity * maxPossibleMultiplier * ROUNDING_PRECISION_FACTOR) / ROUNDING_PRECISION_FACTOR;
        return Result.Success(maxPlannedOutput);
    }
}