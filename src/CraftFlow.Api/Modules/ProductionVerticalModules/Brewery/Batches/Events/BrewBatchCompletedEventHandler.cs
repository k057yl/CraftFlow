using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.Events;

public sealed class BrewBatchCompletedEventHandler : INotificationHandler<BrewBatchCompletedEvent>
{
    private const decimal HUNDRED_PERCENT = 100m;

    private readonly AppDbContext _dbContext;

    public BrewBatchCompletedEventHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(BrewBatchCompletedEvent notification, CancellationToken cancellationToken)
    {
        if (notification.RequiresAging)
            return;

        var batch = await _dbContext.BrewBatches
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

        if (notification.ItemVolumes != null && notification.ItemVolumes.Count > 0)
        {
            finishedStockLot.PopulateItemsFromWeights(notification.ItemVolumes, batch.BatchNumber);
        }
        else if (notification.UnitsCount > 0)
        {
            finishedStockLot.PopulateItemsEvenly(notification.UnitsCount, notification.ActualOutputQuantity, batch.BatchNumber);
        }

        await _dbContext.StockLots.AddAsync(finishedStockLot, cancellationToken);
    }
}