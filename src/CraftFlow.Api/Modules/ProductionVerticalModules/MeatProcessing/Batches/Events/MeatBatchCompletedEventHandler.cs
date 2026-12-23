using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.Events;

public sealed class MeatBatchCompletedEventHandler : INotificationHandler<MeatBatchCompletedEvent>
{
    private const decimal HUNDRED_PERCENT = 100m;

    private readonly AppDbContext _dbContext;

    public MeatBatchCompletedEventHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(MeatBatchCompletedEvent notification, CancellationToken cancellationToken)
    {
        if (notification.RequiresAging)
            return;

        var batch = await _dbContext.MeatBatches
            .AsNoTracking()
            .Include(b => b.ConsumedIngredients)
            .FirstOrDefaultAsync(b => b.Id == notification.BatchId, cancellationToken);

        if (batch is null)
            return;

        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == batch.TargetProductId, cancellationToken);

        if (product is null)
            return;

        var lotIds = batch.ConsumedIngredients.Select(ci => ci.StockLotId).Distinct().ToList();
        var lotPrices = await _dbContext.StockLots
            .AsNoTracking()
            .Where(sl => lotIds.Contains(sl.Id))
            .ToDictionaryAsync(sl => sl.Id, sl => sl.UnitPrice, cancellationToken);

        decimal totalRawCost = batch.ConsumedIngredients
            .Sum(ci => ci.Quantity * lotPrices.GetValueOrDefault(ci.StockLotId, 0m));

        decimal overheadMultiplier = 1m + ((batch.OverheadPercentage ?? 0m) / HUNDRED_PERCENT);
        decimal calculatedUnitCost = notification.ActualOutputQuantity > 0m
            ? (totalRawCost * overheadMultiplier) / notification.ActualOutputQuantity
            : 0m;

        decimal finalUnitPrice = notification.UnitPrice is > 0m
            ? notification.UnitPrice.Value
            : calculatedUnitCost;

        var destWarehouseId = batch.DestinationWarehouseId != Guid.Empty
            ? batch.DestinationWarehouseId
            : batch.WarehouseId;

        var finishedStockLot = StockLot.Create(
            tenantId: batch.TenantId,
            warehouseId: destWarehouseId,
            itemId: batch.TargetProductId,
            unitOfMeasureId: product.UnitOfMeasureId,
            initialQuantity: notification.ActualOutputQuantity,
            unitsCount: notification.UnitsCount,
            unitPrice: finalUnitPrice,
            batchNumber: batch.BatchNumber,
            productionBatchId: batch.Id,
            expirationDate: notification.ExpirationDate
        );

        if (notification.ItemWeights is { Count: > 0 })
        {
            finishedStockLot.PopulateItemsFromWeights(notification.ItemWeights, batch.BatchNumber);
        }
        else if (notification.UnitsCount > 0)
        {
            finishedStockLot.PopulateItemsEvenly(notification.UnitsCount, notification.ActualOutputQuantity, batch.BatchNumber);
        }

        await _dbContext.StockLots.AddAsync(finishedStockLot, cancellationToken);
    }
}