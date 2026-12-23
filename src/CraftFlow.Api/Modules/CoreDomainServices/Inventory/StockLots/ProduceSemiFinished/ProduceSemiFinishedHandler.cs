using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Inventory.StockLots.ProduceSemiFinished;

public sealed class ProduceSemiFinishedHandler : IRequestHandler<ProduceSemiFinishedCommand, Result<Guid>>
{
    private const decimal DEFAULT_CONVERSION_FACTOR = 1.0m;
    private const decimal VOLUME_EPSILON = 0.001m;
    private const int DEFAULT_UNITS_COUNT = 1;
    private const string BATCH_PREFIX = "SF-";
    private const string BATCH_DATE_FORMAT = "ddMMyy";

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public ProduceSemiFinishedHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(ProduceSemiFinishedCommand request, CancellationToken cancellationToken)
    {
        if (request.RecipeId == Guid.Empty ||
            request.SourceWarehouseId == Guid.Empty ||
            request.DestinationWarehouseId == Guid.Empty ||
            request.OutputQuantity <= 0m)
        {
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));
        }

        var recipe = await _dbContext.Recipes
            .Include(r => r.Ingredients)
            .FirstOrDefaultAsync(r => r.Id == request.RecipeId, cancellationToken);

        if (recipe is null)
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Catalog.RECIPE_NOT_FOUND));

        var targetProduct = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == recipe.ProductId, cancellationToken);

        if (targetProduct is null || !targetProduct.IsSemiFinished)
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.General.VALIDATION_ERROR));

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

        var allItemIds = rawMaterialIds.Concat(productIngredientIds).Distinct().ToList();

        var rawMaterials = await _dbContext.RawMaterials
            .Include(rm => rm.UnitOfMeasure)
            .Where(rm => rawMaterialIds.Contains(rm.Id))
            .ToDictionaryAsync(rm => rm.Id, cancellationToken);

        var productIngredients = await _dbContext.Products
            .Include(p => p.UnitOfMeasure)
            .Where(p => productIngredientIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var availableLots = await _dbContext.StockLots
            .Include(s => s.StorageLocations)
            .Where(s => s.WarehouseId == request.SourceWarehouseId && allItemIds.Contains(s.ItemId) && s.Quantity > 0)
            .OrderBy(s => s.CreatedDate)
            .ToListAsync(cancellationToken);

        var allLocationIds = availableLots
            .SelectMany(sl => sl.StorageLocations.Select(l => l.StorageLocationId))
            .Distinct()
            .ToList();

        var allLocations = await _dbContext.StorageLocations
            .Where(sl => allLocationIds.Contains(sl.Id))
            .ToDictionaryAsync(sl => sl.Id, cancellationToken);

        decimal multiplier = request.OutputQuantity / recipe.TargetOutputQuantity;
        decimal totalIngredientsCost = 0m;

        foreach (var ingredient in recipe.Ingredients)
        {
            decimal conversionFactor = DEFAULT_CONVERSION_FACTOR;

            if (ingredient.RawMaterialId.HasValue)
            {
                conversionFactor = rawMaterials.GetValueOrDefault(ingredient.RawMaterialId.Value)?.UnitOfMeasure?.ConversionFactor
                    ?? DEFAULT_CONVERSION_FACTOR;
            }
            else if (ingredient.ProductId.HasValue)
            {
                conversionFactor = productIngredients.GetValueOrDefault(ingredient.ProductId.Value)?.UnitOfMeasure?.ConversionFactor
                    ?? DEFAULT_CONVERSION_FACTOR;
            }

            if (conversionFactor <= 0m)
                conversionFactor = DEFAULT_CONVERSION_FACTOR;

            decimal requiredQuantity = ingredient.Quantity * multiplier * conversionFactor;
            Guid targetItemId = ingredient.ItemId;

            var itemLots = availableLots.Where(s => s.ItemId == targetItemId).ToList();
            if (itemLots.Sum(s => s.Quantity) < requiredQuantity)
                return Result.Failure<Guid>(Error.Validation(ErrorCodes.Production.INSUFFICIENT_RAW_MATERIAL));

            decimal remainingToDeduct = requiredQuantity;

            foreach (var lot in itemLots)
            {
                if (remainingToDeduct <= 0m) break;

                decimal deduct = Math.Min(lot.Quantity, remainingToDeduct);
                lot.AdjustQuantity(-deduct);
                remainingToDeduct -= deduct;
                totalIngredientsCost += deduct * lot.UnitPrice;

                decimal remainingToFree = deduct;
                foreach (var stockLoc in lot.StorageLocations)
                {
                    if (remainingToFree <= 0m) break;

                    if (allLocations.TryGetValue(stockLoc.StorageLocationId, out var loc))
                    {
                        decimal amountToFree = Math.Min(stockLoc.AllocatedQuantity, remainingToFree);
                        loc.AddVolume(-amountToFree);
                        stockLoc.UpdateQuantity(stockLoc.AllocatedQuantity - amountToFree);

                        if (loc.CurrentVolume <= VOLUME_EPSILON)
                            loc.ClearVolume();

                        remainingToFree -= amountToFree;
                    }
                }
            }
        }

        decimal overheadPct = request.OverheadPercentage ?? recipe.DefaultOverheadPercentage ?? 0m;
        decimal overheadMultiplier = 1m + (overheadPct / 100m);
        decimal unitPrice = Math.Round((totalIngredientsCost * overheadMultiplier) / request.OutputQuantity, 4);

        int? shelfLifeDays = request.ShelfLifeDays ?? recipe.DefaultShelfLifeDays;
        DateTime? expirationDate = shelfLifeDays is > 0
            ? DateTime.UtcNow.AddDays(shelfLifeDays.Value)
            : null;

        string batchNumber = !string.IsNullOrWhiteSpace(request.BatchNumber)
            ? request.BatchNumber.Trim()
            : $"{BATCH_PREFIX}{DateTime.UtcNow.ToString(BATCH_DATE_FORMAT)}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";

        var semiFinishedLot = StockLot.Create(
            tenantId: _tenantContext.TenantId,
            warehouseId: request.DestinationWarehouseId,
            itemId: targetProduct.Id,
            unitOfMeasureId: targetProduct.UnitOfMeasureId,
            initialQuantity: request.OutputQuantity,
            unitsCount: DEFAULT_UNITS_COUNT,
            unitPrice: unitPrice,
            batchNumber: batchNumber,
            productionBatchId: null,
            supplierId: null,
            expirationDate: expirationDate
        );

        await _dbContext.StockLots.AddAsync(semiFinishedLot, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(semiFinishedLot.Id);
    }
}