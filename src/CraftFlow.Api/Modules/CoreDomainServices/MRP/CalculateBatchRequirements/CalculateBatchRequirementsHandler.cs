using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateBatchRequirements;

public class CalculateBatchRequirementsHandler : IRequestHandler<CalculateBatchRequirementsQuery, Result<List<RequirementItemDto>>>
{
    private const decimal DEFAULT_CONVERSION_FACTOR = 1.0m;
    private const int QUANTITY_ROUNDING_DECIMALS = 4;

    private readonly AppDbContext _dbContext;

    public CalculateBatchRequirementsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<RequirementItemDto>>> Handle(CalculateBatchRequirementsQuery request, CancellationToken cancellationToken)
    {
        var recipe = await _dbContext.Recipes
            .AsNoTracking()
            .Include(r => r.Ingredients)
                .ThenInclude(i => i.RawMaterial)
                    .ThenInclude(rm => rm.UnitOfMeasure)
            .FirstOrDefaultAsync(r => r.Id == request.RecipeId, cancellationToken);

        if (recipe == null || recipe.TargetOutputQuantity <= 0 || recipe.Ingredients == null || !recipe.Ingredients.Any())
        {
            return Result.Success(new List<RequirementItemDto>());
        }

        var rawMaterialIds = recipe.Ingredients.Select(i => i.RawMaterialId).ToList();

        var stockLots = await _dbContext.StockLots
            .AsNoTracking()
            .Where(s => s.WarehouseId == request.WarehouseId && rawMaterialIds.Contains(s.ItemId) && s.Quantity > 0)
            .ToListAsync(cancellationToken);

        var multiplier = request.PlannedQty / recipe.TargetOutputQuantity;
        var items = new List<RequirementItemDto>();

        foreach (var ingredient in recipe.Ingredients)
        {
            var rawMaterial = ingredient.RawMaterial;
            var matName = rawMaterial?.Name ?? DomainConstants.Defaults.DEFAULT_MATERIAL_NAME;

            decimal conversionFactor = rawMaterial?.UnitOfMeasure?.ConversionFactor ?? DEFAULT_CONVERSION_FACTOR;
            if (conversionFactor <= 0m) conversionFactor = DEFAULT_CONVERSION_FACTOR;

            decimal requiredInBaseUnits = ingredient.Quantity * multiplier * conversionFactor;
            decimal requiredQty = Math.Round(requiredInBaseUnits, QUANTITY_ROUNDING_DECIMALS);

            decimal totalAvailable = stockLots
                .Where(s => s.ItemId == ingredient.RawMaterialId)
                .Sum(s => s.Quantity);

            decimal roundedAvailable = Math.Round(totalAvailable, QUANTITY_ROUNDING_DECIMALS);
            bool isSufficient = totalAvailable >= requiredQty;

            items.Add(new RequirementItemDto(matName, requiredQty, roundedAvailable, isSufficient));
        }

        return Result.Success(items);
    }
}