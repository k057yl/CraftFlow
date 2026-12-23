using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Finance.Costing.EstimateCost;

public class EstimateCostHandler : IRequestHandler<EstimateCostQuery, Result<decimal>>
{
    private const decimal DEFAULT_CONVERSION_FACTOR = 1.0m;
    private const int COST_DECIMAL_PLACES = 2;

    private readonly AppDbContext _dbContext;

    public EstimateCostHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<decimal>> Handle(EstimateCostQuery request, CancellationToken cancellationToken)
    {
        var recipe = await _dbContext.Recipes
            .AsNoTracking()
            .Include(r => r.Ingredients)
            .FirstOrDefaultAsync(r => r.Id == request.RecipeId, cancellationToken);

        if (recipe == null || recipe.TargetOutputQuantity <= 0 || recipe.Ingredients == null || !recipe.Ingredients.Any())
        {
            return Result.Success(0m);
        }

        var rawMaterialIds = recipe.Ingredients
            .Where(i => i.RawMaterialId.HasValue)
            .Select(i => i.RawMaterialId!.Value)
            .Distinct()
            .ToList();

        var productIngredientIds = recipe.Ingredients
            .Where(i => i.ProductId.HasValue)
            .Select(i => i.ProductId!.Value)
            .Distinct()
            .ToList();

        var rawMaterials = await _dbContext.RawMaterials
            .AsNoTracking()
            .Include(rm => rm.UnitOfMeasure)
            .Where(rm => rawMaterialIds.Contains(rm.Id))
            .ToDictionaryAsync(rm => rm.Id, cancellationToken);

        var productIngredients = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.UnitOfMeasure)
            .Where(p => productIngredientIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var multiplier = request.PlannedQty / recipe.TargetOutputQuantity;
        decimal totalEstimatedCost = 0m;

        foreach (var ingredient in recipe.Ingredients)
        {
            var ingUom = ingredient.RawMaterialId.HasValue
                ? rawMaterials.GetValueOrDefault(ingredient.RawMaterialId.Value)?.UnitOfMeasure
                : (ingredient.ProductId.HasValue
                    ? productIngredients.GetValueOrDefault(ingredient.ProductId.Value)?.UnitOfMeasure
                    : null);

            if (ingUom == null) continue;

            var conversionFactor = ingUom.ConversionFactor > 0m ? ingUom.ConversionFactor : DEFAULT_CONVERSION_FACTOR;
            var normalizedRequiredQty = ingredient.Quantity * multiplier * conversionFactor;
            var targetItemId = ingredient.ItemId;

            var activeLots = await _dbContext.StockLots
                .AsNoTracking()
                .Include(s => s.UnitOfMeasure)
                .Where(s => s.ItemId == targetItemId && s.Quantity > 0)
                .ToListAsync(cancellationToken);

            var validLots = activeLots.Where(l => l.UnitOfMeasure != null && l.UnitOfMeasure.Type == ingUom.Type).ToList();

            decimal totalStockCost = 0m;
            decimal totalBaseStockQuantity = 0m;

            foreach (var lot in validLots)
            {
                totalStockCost += lot.Quantity * lot.UnitPrice;
                totalBaseStockQuantity += lot.Quantity;
            }

            if (totalBaseStockQuantity > 0)
            {
                var costPerBaseUnit = totalStockCost / totalBaseStockQuantity;
                totalEstimatedCost += normalizedRequiredQty * costPerBaseUnit;
            }
        }

        return Result.Success(Math.Round(totalEstimatedCost, COST_DECIMAL_PLACES));
    }
}