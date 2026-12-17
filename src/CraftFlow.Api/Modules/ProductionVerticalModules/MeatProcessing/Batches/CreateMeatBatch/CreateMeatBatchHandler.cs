using CraftFlow.Api.Core.Enums;
using CraftFlow.Api.Core.Infrastructure.Notifications;
using CraftFlow.Api.Core.Infrastructure.Notifications.TG;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.CreateMeatBatch;

public sealed class CreateMeatBatchHandler : IRequestHandler<CreateMeatBatchCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly INotificationQueue _notificationQueue;

    public CreateMeatBatchHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        INotificationQueue notificationQueue)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _notificationQueue = notificationQueue;
    }

    public async Task<Result<Guid>> Handle(CreateMeatBatchCommand command, CancellationToken cancellationToken)
    {
        var req = command.Request;

        if (req.RawMeatWeightKg <= 0)
            return Result.Failure<Guid>(ErrorCodes.General.VALUE_REQUIRED);

        var recipe = await _dbContext.Recipes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == req.RecipeId, cancellationToken);

        if (recipe is null)
            return Result.Failure<Guid>(ErrorCodes.Catalog.RECIPE_NOT_FOUND);

        var location = await _dbContext.StorageLocations
            .FirstOrDefaultAsync(l => l.Id == req.EquipmentLocationId, cancellationToken);

        if (location is null)
            return Result.Failure<Guid>(ErrorCodes.Inventory.LOCATION_NOT_FOUND);

        var responsibleUserId = req.ResponsibleUserId ?? _tenantContext.UserId;

        var batch = MeatBatch.Create(
            tenantId: _tenantContext.TenantId,
            recipeId: req.RecipeId,
            targetProductId: recipe.ProductId,
            warehouseId: req.WarehouseId,
            destinationWarehouseId: req.DestinationWarehouseId,
            equipmentLocationId: req.EquipmentLocationId,
            batchNumber: req.BatchNumber.Trim(),
            recipeName: recipe.Name,
            rawMeatWeightKg: req.RawMeatWeightKg,
            chamberOrHookInfo: req.ChamberOrHookInfo?.Trim() ?? string.Empty,
            targetDurationMinutes: recipe.TargetDurationMinutes,
            responsibleUserId: responsibleUserId != Guid.Empty ? responsibleUserId : null);

        _dbContext.MeatBatches.Add(batch);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (batch.ResponsibleUserId.HasValue)
        {
            var user = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == batch.ResponsibleUserId.Value, cancellationToken);

            if (user is { TelegramChatId: not null, IsTelegramNotificationsEnabled: true })
            {
                var message = TelegramTemplates.GetMeatBatchStarted(
                    batch.BatchNumber,
                    batch.TargetDurationMinutes,
                    user.TelegramLanguageCode);

                await _notificationQueue.QueueNotificationAsync(
                    new NotificationJob(NotificationType.TELEGRAM, user.Id.ToString(), string.Empty, message),
                    cancellationToken);
            }
        }

        return Result.Success(batch.Id);
    }
}