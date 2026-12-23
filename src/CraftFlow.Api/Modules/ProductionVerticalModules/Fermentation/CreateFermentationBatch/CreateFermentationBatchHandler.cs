using CraftFlow.Api.Core.Enums;
using CraftFlow.Api.Core.Infrastructure.Notifications;
using CraftFlow.Api.Core.Infrastructure.Notifications.TG;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static CraftFlow.Api.Core.Constants.SecurityConstants;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.CreateFermentationBatch;

public sealed class CreateFermentationBatchHandler : IRequestHandler<CreateFermentationBatchCommand, Result<Guid>>
{
    private const decimal DEFAULT_CONVERSION_FACTOR = 1.0m;

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IMemoryCache _cache;
    private readonly INotificationQueue _notificationQueue;

    public CreateFermentationBatchHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        IMemoryCache cache,
        INotificationQueue notificationQueue)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _cache = cache;
        _notificationQueue = notificationQueue;
    }

    public async Task<Result<Guid>> Handle(CreateFermentationBatchCommand request, CancellationToken cancellationToken)
    {
        var equipmentLocation = await _dbContext.StorageLocations
            .FirstOrDefaultAsync(l => l.Id == request.EquipmentLocationId, cancellationToken);

        if (equipmentLocation is null)
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Inventory.LOCATION_NOT_FOUND));

        if (equipmentLocation.Status != StorageLocationStatus.AVAILABLE)
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.Inventory.LOCATION_NOT_AVAILABLE));

        var recipe = await _dbContext.Recipes
            .IgnoreQueryFilters()
            .Include(r => r.Ingredients)
            .FirstOrDefaultAsync(r => r.Id == request.RecipeId, cancellationToken);

        if (recipe is null)
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Catalog.RECIPE_NOT_FOUND));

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

        var multiplier = request.SubstrateWeightKg / recipe.TargetOutputQuantity;

        var allStockLots = await _dbContext.StockLots
            .Include(s => s.StorageLocations)
            .Where(s => s.WarehouseId == request.WarehouseId && allItemIds.Contains(s.ItemId) && s.Quantity > 0)
            .OrderBy(s => s.CreatedDate)
            .ToListAsync(cancellationToken);

        var allLocationIds = allStockLots
            .SelectMany(sl => sl.StorageLocations.Select(l => l.StorageLocationId))
            .Distinct()
            .ToList();

        var allLocations = await _dbContext.StorageLocations
            .Where(sl => allLocationIds.Contains(sl.Id))
            .ToListAsync(cancellationToken);

        var batchNumber = !string.IsNullOrWhiteSpace(request.BatchName)
            ? request.BatchName
            : $"{DomainConstants.Numbering.BATCH_PREFIX}{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";

        var responsibleUserId = request.ResponsibleUserId ?? (_tenantContext.UserId != Guid.Empty ? _tenantContext.UserId : null);

        var durationMinutes = request.CustomDurationMinutes is > 0
            ? request.CustomDurationMinutes.Value
            : recipe.TargetDurationMinutes;

        var batch = FermentationBatch.Create(
            tenantId: _tenantContext.TenantId,
            recipeId: recipe.Id,
            targetProductId: recipe.ProductId,
            warehouseId: request.WarehouseId,
            destinationWarehouseId: request.DestinationWarehouseId,
            equipmentLocationId: request.EquipmentLocationId,
            batchNumber: batchNumber,
            recipeName: recipe.Name,
            substrateWeightKg: request.SubstrateWeightKg,
            saltPercentage: 0m,
            targetTemperature: request.TargetTemperature,
            vesselInfo: equipmentLocation.Name,
            targetDurationMinutes: durationMinutes,
            initialPh: request.InitialPh,
            responsibleUserId: responsibleUserId
        );

        foreach (var recipeIngredient in recipe.Ingredients)
        {
            decimal conversionFactor = DEFAULT_CONVERSION_FACTOR;

            if (recipeIngredient.RawMaterialId.HasValue)
            {
                var rawMaterial = rawMaterials.GetValueOrDefault(recipeIngredient.RawMaterialId.Value);
                conversionFactor = rawMaterial?.UnitOfMeasure?.ConversionFactor ?? DEFAULT_CONVERSION_FACTOR;
            }
            else if (recipeIngredient.ProductId.HasValue)
            {
                var product = productIngredients.GetValueOrDefault(recipeIngredient.ProductId.Value);
                conversionFactor = product?.UnitOfMeasure?.ConversionFactor ?? DEFAULT_CONVERSION_FACTOR;
            }

            if (conversionFactor <= 0m) conversionFactor = DEFAULT_CONVERSION_FACTOR;

            var requiredQuantity = recipeIngredient.Quantity * multiplier * conversionFactor;
            var targetItemId = recipeIngredient.ItemId;

            var availableLots = allStockLots.Where(s => s.ItemId == targetItemId).ToList();
            var totalAvailable = availableLots.Sum(s => s.Quantity);

            if (totalAvailable < requiredQuantity)
                return Result.Failure<Guid>(Error.Validation(ErrorCodes.Production.INSUFFICIENT_RAW_MATERIAL));

            var remainingToDeduct = requiredQuantity;

            foreach (var lot in availableLots)
            {
                if (remainingToDeduct <= 0) break;

                var deduct = Math.Min(lot.Quantity, remainingToDeduct);
                lot.AdjustQuantity(-deduct);
                remainingToDeduct -= deduct;

                decimal remainingToFree = deduct;
                foreach (var stockLoc in lot.StorageLocations)
                {
                    if (remainingToFree <= 0) break;

                    var loc = allLocations.FirstOrDefault(l => l.Id == stockLoc.StorageLocationId);
                    if (loc != null)
                    {
                        decimal amountToFree = Math.Min(stockLoc.AllocatedQuantity, remainingToFree);
                        loc.AddVolume(-amountToFree);
                        remainingToFree -= amountToFree;
                    }
                }

                batch.AddConsumedIngredient(lot.Id, targetItemId, deduct);
            }
        }

        equipmentLocation.LockForProduction(batch.Id);

        await _dbContext.FermentationBatches.AddAsync(batch, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _cache.Remove(CacheKeys.QuotaBatches(_tenantContext.TenantId, DateTime.UtcNow));

        if (responsibleUserId.HasValue)
        {
            if (batch.TargetDurationMinutes >= TelegramBotConstants.SHORT_BATCH_MAX_MINUTES)
            {
                var recipient = await _dbContext.Users
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(u => u.Id == responsibleUserId.Value && u.TelegramChatId != null && u.IsTelegramNotificationsEnabled)
                    .Select(u => new { u.Id, u.TelegramLanguageCode })
                    .FirstOrDefaultAsync(cancellationToken);

                if (recipient != null)
                {
                    var body = TelegramTemplates.GetFermentationBatchStarted(
                        batch.BatchNumber,
                        batch.TargetDurationMinutes,
                        recipient.TelegramLanguageCode);

                    await _notificationQueue.QueueNotificationAsync(
                        new NotificationJob(NotificationType.TELEGRAM, recipient.Id.ToString(), string.Empty, body),
                        cancellationToken);
                }
            }

            batch.AdvanceNotificationStage(BatchNotificationStage.STARTED_SENT);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(batch.Id);
    }
}