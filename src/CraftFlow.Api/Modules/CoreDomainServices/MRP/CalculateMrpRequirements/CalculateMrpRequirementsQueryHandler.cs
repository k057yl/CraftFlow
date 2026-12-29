using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Dtos.MRP;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Enums.Fermrntation;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateMrpRequirements;

public sealed class CalculateMrpRequirementsQueryHandler : IRequestHandler<CalculateMrpRequirementsQuery, Result<MrpReportDto>>
{
    private const decimal DEFAULT_CONVERSION_FACTOR = 1.0m;
    private const decimal QUANTITY_EPSILON = 0.0001m;
    private const int MAX_RECIPE_DEPTH = 5;
    private const int ROUNDING_DECIMALS = 3;

    private readonly AppDbContext _dbContext;

    public CalculateMrpRequirementsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<MrpReportDto>> Handle(CalculateMrpRequirementsQuery request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var products = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.UnitOfMeasure)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var rawMaterials = await _dbContext.RawMaterials
            .AsNoTracking()
            .Include(rm => rm.UnitOfMeasure)
            .ToDictionaryAsync(rm => rm.Id, cancellationToken);

        var recipes = await _dbContext.Recipes
            .AsNoTracking()
            .Include(r => r.Ingredients)
            .Where(r => r.IsActive)
            .ToListAsync(cancellationToken);

        var primaryRecipeByProductId = recipes
            .GroupBy(r => r.ProductId)
            .ToDictionary(g => g.Key, g => g.First());

        var validStockLots = await _dbContext.StockLots
            .AsNoTracking()
            .Where(sl => sl.Quantity > 0m && (sl.ExpirationDate == null || sl.ExpirationDate >= nowUtc))
            .ToListAsync(cancellationToken);

        var stockByItemId = validStockLots
            .GroupBy(sl => sl.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var recipesById = recipes.ToDictionary(r => r.Id);
        var inProductionByProductId = await LoadInProductionQuantitiesAsync(recipesById, cancellationToken);

        var orderedByProductId = new Dictionary<Guid, decimal>();
        if (request.IncludeCustomerOrders)
        {
            var ordersQuery = _dbContext.SalesOrders
                .AsNoTracking()
                .Include(o => o.Items)
                .Where(o => o.Status == OrderState.DRAFT
                         || o.Status == OrderState.CONFIRMED
                         || o.Status == OrderState.PARTIALLY_SHIPPED);

            if (request.OrdersFromUtc.HasValue)
                ordersQuery = ordersQuery.Where(o => (o.DesiredDeliveryDate ?? o.CreatedAt) >= request.OrdersFromUtc.Value);

            if (request.OrdersToUtc.HasValue)
                ordersQuery = ordersQuery.Where(o => (o.DesiredDeliveryDate ?? o.CreatedAt) <= request.OrdersToUtc.Value);

            var activeOrders = await ordersQuery.ToListAsync(cancellationToken);
            var orderItems = activeOrders
                .SelectMany(o => o.Items)
                .Where(i => i.RemainingQuantity > QUANTITY_EPSILON)
                .ToList();

            var lotIds = orderItems
                .Where(i => i.ProductId == Guid.Empty && i.StockLotId.HasValue)
                .Select(i => i.StockLotId!.Value)
                .Distinct()
                .ToList();

            var lotToItemMap = lotIds.Count > 0
                ? await _dbContext.StockLots
                    .AsNoTracking()
                    .Where(sl => lotIds.Contains(sl.Id))
                    .ToDictionaryAsync(sl => sl.Id, sl => sl.ItemId, cancellationToken)
                : [];

            foreach (var item in orderItems)
            {
                var productId = item.ProductId != Guid.Empty
                    ? item.ProductId
                    : (item.StockLotId.HasValue && lotToItemMap.TryGetValue(item.StockLotId.Value, out var mappedId) ? mappedId : Guid.Empty);

                if (productId == Guid.Empty) continue;

                orderedByProductId[productId] = orderedByProductId.GetValueOrDefault(productId) + item.RemainingQuantity;
            }
        }

        var productDemands = new List<ProductDemandSummaryDto>();
        var productionPlanByRecipeId = new Dictionary<Guid, decimal>();

        foreach (var (productId, orderedQty) in orderedByProductId.OrderBy(x => products.GetValueOrDefault(x.Key)?.Name))
        {
            if (!products.TryGetValue(productId, out var product))
                continue;

            var inStockQty = stockByItemId.GetValueOrDefault(productId);
            var inProdQty = inProductionByProductId.GetValueOrDefault(productId);
            var shortageToProduce = Math.Max(0m, orderedQty - inStockQty - inProdQty);

            primaryRecipeByProductId.TryGetValue(productId, out var recipe);

            productDemands.Add(new ProductDemandSummaryDto(
                ProductId: productId,
                ProductName: product.Name,
                UnitCode: product.UnitOfMeasure?.Code ?? string.Empty,
                OrderedQuantity: Math.Round(orderedQty, ROUNDING_DECIMALS),
                InStockQuantity: Math.Round(inStockQty, ROUNDING_DECIMALS),
                InProductionQuantity: Math.Round(inProdQty, ROUNDING_DECIMALS),
                ShortageToProduceQuantity: Math.Round(shortageToProduce, ROUNDING_DECIMALS)
            ));

            if (shortageToProduce > QUANTITY_EPSILON && recipe != null)
            {
                productionPlanByRecipeId[recipe.Id] = productionPlanByRecipeId.GetValueOrDefault(recipe.Id) + shortageToProduce;
            }
        }

        if (request.ManualPlans != null)
        {
            foreach (var manual in request.ManualPlans.Where(m => m.RecipeId != Guid.Empty && m.PlannedQuantity > 0m))
            {
                productionPlanByRecipeId[manual.RecipeId] = productionPlanByRecipeId.GetValueOrDefault(manual.RecipeId) + manual.PlannedQuantity;
            }
        }

        if (productionPlanByRecipeId.Count == 0)
        {
            return Result.Success(new MrpReportDto(nowUtc, productDemands, []));
        }

        var rawRequirements = new Dictionary<Guid, decimal>();
        var availableSemiFinishedStock = stockByItemId
            .Where(kv => products.TryGetValue(kv.Key, out var p) && p.IsSemiFinished)
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        foreach (var (recipeId, plannedOutput) in productionPlanByRecipeId)
        {
            if (!recipesById.TryGetValue(recipeId, out var recipe))
                continue;

            ExplodeRecipe(
                recipe,
                plannedOutput,
                primaryRecipeByProductId,
                rawMaterials,
                products,
                availableSemiFinishedStock,
                rawRequirements,
                depth: 0);
        }

        var onOrderByRawId = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Where(po => po.Status == PurchaseOrderStatus.DRAFT || po.Status == PurchaseOrderStatus.SUBMITTED)
            .SelectMany(po => po.Items)
            .GroupBy(i => i.RawMaterialId)
            .Select(g => new { RawMaterialId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.RawMaterialId, x => x.Qty, cancellationToken);

        var lastPurchaseHints = await LoadLastSupplierHintsAsync(rawRequirements.Keys, cancellationToken);

        var summary = new List<SummaryRequirementDto>();
        foreach (var (rawMaterialId, requiredQty) in rawRequirements.OrderBy(x => rawMaterials.GetValueOrDefault(x.Key)?.Name))
        {
            if (!rawMaterials.TryGetValue(rawMaterialId, out var rm))
                continue;

            var stockQty = stockByItemId.GetValueOrDefault(rawMaterialId);
            var onOrderQty = onOrderByRawId.GetValueOrDefault(rawMaterialId);
            var shortageQty = Math.Max(0m, requiredQty - stockQty - onOrderQty);

            lastPurchaseHints.TryGetValue(rawMaterialId, out var hint);

            summary.Add(new SummaryRequirementDto(
                RawMaterialId: rawMaterialId,
                RawMaterialName: rm.Name,
                UnitCode: rm.UnitOfMeasure?.Code ?? string.Empty,
                TotalRequiredQuantity: Math.Round(requiredQty, ROUNDING_DECIMALS),
                CurrentStockQuantity: Math.Round(stockQty, ROUNDING_DECIMALS),
                OnOrderQuantity: Math.Round(onOrderQty, ROUNDING_DECIMALS),
                ShortageQuantity: Math.Round(shortageQty, ROUNDING_DECIMALS),
                SuggestedSupplierId: hint?.SupplierId,
                SuggestedUnitPrice: hint?.UnitPrice ?? 0m
            ));
        }

        return Result.Success(new MrpReportDto(nowUtc, productDemands, summary));
    }

    private static void ExplodeRecipe(
        Recipe recipe,
        decimal plannedOutput,
        IReadOnlyDictionary<Guid, Recipe> primaryRecipeByProductId,
        IReadOnlyDictionary<Guid, RawMaterial> rawMaterials,
        IReadOnlyDictionary<Guid, Product> products,
        Dictionary<Guid, decimal> availableSemiFinishedStock,
        Dictionary<Guid, decimal> rawRequirements,
        int depth)
    {
        if (depth > MAX_RECIPE_DEPTH || recipe.TargetOutputQuantity <= 0m || plannedOutput <= 0m)
            return;

        var multiplier = plannedOutput / recipe.TargetOutputQuantity;

        foreach (var ingredient in recipe.Ingredients)
        {
            if (ingredient.RawMaterialId.HasValue)
            {
                var rmId = ingredient.RawMaterialId.Value;
                if (!rawMaterials.TryGetValue(rmId, out var rm))
                    continue;

                var factor = rm.UnitOfMeasure?.ConversionFactor ?? DEFAULT_CONVERSION_FACTOR;
                if (factor <= 0m) factor = DEFAULT_CONVERSION_FACTOR;

                rawRequirements[rmId] = rawRequirements.GetValueOrDefault(rmId) + (ingredient.Quantity * multiplier * factor);
            }
            else if (ingredient.ProductId.HasValue)
            {
                var sfProductId = ingredient.ProductId.Value;
                if (!products.TryGetValue(sfProductId, out var sfProduct))
                    continue;

                var factor = sfProduct.UnitOfMeasure?.ConversionFactor ?? DEFAULT_CONVERSION_FACTOR;
                if (factor <= 0m) factor = DEFAULT_CONVERSION_FACTOR;

                var reqSfQty = ingredient.Quantity * multiplier * factor;
                var inStockSf = availableSemiFinishedStock.GetValueOrDefault(sfProductId);
                var usedFromStock = Math.Min(inStockSf, reqSfQty);

                if (usedFromStock > 0m)
                {
                    availableSemiFinishedStock[sfProductId] = inStockSf - usedFromStock;
                }

                var sfToProduce = reqSfQty - usedFromStock;
                if (sfToProduce > QUANTITY_EPSILON && primaryRecipeByProductId.TryGetValue(sfProductId, out var sfRecipe))
                {
                    ExplodeRecipe(
                        sfRecipe,
                        sfToProduce,
                        primaryRecipeByProductId,
                        rawMaterials,
                        products,
                        availableSemiFinishedStock,
                        rawRequirements,
                        depth + 1);
                }
            }
        }
    }

    private async Task<Dictionary<Guid, decimal>> LoadInProductionQuantitiesAsync(
        IReadOnlyDictionary<Guid, Recipe> recipesById,
        CancellationToken ct)
    {
        var result = new Dictionary<Guid, decimal>();

        void AddByRecipe(Guid recipeId, decimal qty)
        {
            if (qty <= 0m || !recipesById.TryGetValue(recipeId, out var r)) return;
            result[r.ProductId] = result.GetValueOrDefault(r.ProductId) + qty;
        }

        var cheeseBatches = await _dbContext.CheeseBatches
            .AsNoTracking()
            .Where(b => b.State != BatchState.COMPLETED && b.State != BatchState.DISCARDED && b.State != BatchState.DRAFT)
            .Select(b => new { b.RecipeId, b.PlannedOutputQuantity })
            .ToListAsync(ct);
        foreach (var b in cheeseBatches) AddByRecipe(b.RecipeId, b.PlannedOutputQuantity);

        var brewBatches = await _dbContext.BrewBatches
            .AsNoTracking()
            .Where(b => b.Stage == BrewStage.BREWING_AND_PRIMARY || b.Stage == BrewStage.IN_AGING)
            .Select(b => new { b.RecipeId, b.PlannedVolumeLiters })
            .ToListAsync(ct);
        foreach (var b in brewBatches) AddByRecipe(b.RecipeId, b.PlannedVolumeLiters);

        var meatBatches = await _dbContext.MeatBatches
            .AsNoTracking()
            .Where(b => b.Stage == MeatBatchStage.CURING_SALTING || b.Stage == MeatBatchStage.IN_AGING)
            .Select(b => new { b.RecipeId, b.RawMeatWeightKg })
            .ToListAsync(ct);
        foreach (var b in meatBatches) AddByRecipe(b.RecipeId, b.RawMeatWeightKg);

        var fermBatches = await _dbContext.FermentationBatches
            .AsNoTracking()
            .Where(b => b.Stage == FermentationStage.ACTIVE_WARM || b.Stage == FermentationStage.COLD_RETARDATION)
            .Select(b => new { b.RecipeId, b.SubstrateWeightKg })
            .ToListAsync(ct);
        foreach (var b in fermBatches) AddByRecipe(b.RecipeId, b.SubstrateWeightKg);

        return result;
    }

    private sealed record SupplierPriceHint(Guid SupplierId, decimal UnitPrice);

    private async Task<Dictionary<Guid, SupplierPriceHint>> LoadLastSupplierHintsAsync(
        IEnumerable<Guid> rawMaterialIds,
        CancellationToken ct)
    {
        var ids = rawMaterialIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        var recentPoLines = await (
            from po in _dbContext.PurchaseOrders.AsNoTracking()
            from item in po.Items
            where ids.Contains(item.RawMaterialId) && po.Status != PurchaseOrderStatus.CANCELLED
            orderby po.CreatedAt descending
            select new { item.RawMaterialId, po.SupplierId, item.UnitPrice }
        ).ToListAsync(ct);

        var hints = new Dictionary<Guid, SupplierPriceHint>();
        foreach (var line in recentPoLines)
        {
            if (!hints.ContainsKey(line.RawMaterialId))
            {
                hints[line.RawMaterialId] = new SupplierPriceHint(line.SupplierId, line.UnitPrice);
            }
        }

        var missingIds = ids.Where(id => !hints.ContainsKey(id)).ToList();
        if (missingIds.Count > 0)
        {
            var recentLots = await _dbContext.StockLots
                .AsNoTracking()
                .Where(sl => missingIds.Contains(sl.ItemId) && sl.SupplierId != null)
                .OrderByDescending(sl => sl.CreatedDate)
                .Select(sl => new { sl.ItemId, SupplierId = sl.SupplierId!.Value, sl.UnitPrice })
                .ToListAsync(ct);

            foreach (var lot in recentLots)
            {
                if (!hints.ContainsKey(lot.ItemId))
                {
                    hints[lot.ItemId] = new SupplierPriceHint(lot.SupplierId, lot.UnitPrice);
                }
            }
        }

        return hints;
    }
}