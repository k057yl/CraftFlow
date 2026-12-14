using CraftFlow.Api.Core.Enums;
using CraftFlow.Api.Core.Infrastructure.Notifications;
using CraftFlow.Api.Core.Infrastructure.Notifications.TG;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.StartProductionBatch;

public class StartCheeseBatchHandler : IRequestHandler<StartCheeseBatchCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IMemoryCache _cache;
    private readonly INotificationQueue _notificationQueue;

    public StartCheeseBatchHandler(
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

    public async Task<Result<Guid>> Handle(StartCheeseBatchCommand request, CancellationToken cancellationToken)
    {
        var equipmentLocation = await _dbContext.StorageLocations
            .FirstOrDefaultAsync(l => l.Id == request.EquipmentLocationId, cancellationToken);

        if (equipmentLocation == null)
        {
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Inventory.LOCATION_NOT_FOUND));
        }

        if (equipmentLocation.Status != StorageLocationStatus.AVAILABLE)
        {
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.Inventory.LOCATION_NOT_AVAILABLE));
        }

        var recipe = await _dbContext.Recipes
            .IgnoreQueryFilters()
            .Include(r => r.Ingredients)
            .FirstOrDefaultAsync(r => r.Id == request.RecipeId, cancellationToken);

        if (recipe == null)
        {
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Catalog.RECIPE_NOT_FOUND));
        }

        var rawMaterialIds = recipe.Ingredients.Select(i => i.RawMaterialId).ToList();

        var rawMaterials = await _dbContext.RawMaterials
            .Include(rm => rm.UnitOfMeasure)
            .Where(rm => rawMaterialIds.Contains(rm.Id))
            .ToDictionaryAsync(rm => rm.Id, cancellationToken);

        var multiplier = request.PlannedOutputQuantity / recipe.TargetOutputQuantity;

        var allStockLots = await _dbContext.StockLots
            .Include(s => s.StorageLocations)
            .Where(s => s.WarehouseId == request.WarehouseId && rawMaterialIds.Contains(s.ItemId) && s.Quantity > 0)
            .OrderBy(s => s.CreatedDate)
            .ToListAsync(cancellationToken);

        var allLocationIds = allStockLots.SelectMany(sl => sl.StorageLocations.Select(l => l.StorageLocationId)).Distinct().ToList();
        var allLocations = await _dbContext.StorageLocations
            .Where(sl => allLocationIds.Contains(sl.Id))
            .ToListAsync(cancellationToken);

        var consumedIngredientsToSave = new List<CheeseConsumedIngredient>();

        foreach (var recipeIngredient in recipe.Ingredients)
        {
            var rawMaterial = rawMaterials.GetValueOrDefault(recipeIngredient.RawMaterialId);
            decimal conversionFactor = rawMaterial?.UnitOfMeasure?.ConversionFactor ?? 1.0m;
            if (conversionFactor <= 0m) conversionFactor = 1.0m;

            var requiredQuantity = recipeIngredient.Quantity * multiplier * conversionFactor;

            var availableLots = allStockLots.Where(s => s.ItemId == recipeIngredient.RawMaterialId).ToList();
            var totalAvailable = availableLots.Sum(s => s.Quantity);

            if (totalAvailable < requiredQuantity)
            {
                return Result.Failure<Guid>(Error.Validation(ErrorCodes.Production.INSUFFICIENT_RAW_MATERIAL));
            }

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

                consumedIngredientsToSave.Add(CheeseConsumedIngredient.Create(
                    Guid.Empty,
                    lot.Id,
                    recipeIngredient.RawMaterialId,
                    deduct,
                    Guid.Empty
                ));
            }
        }

        var destinationWarehouse = request.DestinationWarehouseId != Guid.Empty
            ? request.DestinationWarehouseId
            : request.WarehouseId;

        var responsibleUserId = request.ResponsibleUserId ?? (_tenantContext.UserId != Guid.Empty ? _tenantContext.UserId : null);

        var durationMinutes = request.CustomDurationMinutes is > 0
            ? request.CustomDurationMinutes.Value
            : recipe.TargetDurationMinutes;

        var batch = CheeseBatch.Create(
            request.RecipeId,
            recipe.ProductId,
            request.WarehouseId,
            destinationWarehouse,
            request.EquipmentLocationId,
            request.PlannedOutputQuantity,
            durationMinutes,
            request.Name,
            responsibleUserId: responsibleUserId
        );

        batch.Start();

        equipmentLocation.LockForProduction(batch.Id);

        _dbContext.CheeseBatches.Add(batch);

        foreach (var consumed in consumedIngredientsToSave)
        {
            var finalConsumed = CheeseConsumedIngredient.Create(batch.Id, consumed.StockLotId, consumed.RawMaterialId, consumed.Quantity, batch.TenantId);
            _dbContext.CheeseConsumedIngredients.Add(finalConsumed);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var batchQuotaCacheKey = $"quota:batches:{_tenantContext.TenantId}:{DateTime.UtcNow:yyyyMM}";
        _cache.Remove(batchQuotaCacheKey);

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
                    var body = TelegramTemplates.GetCheeseBatchStarted(
                        batch.Name,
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