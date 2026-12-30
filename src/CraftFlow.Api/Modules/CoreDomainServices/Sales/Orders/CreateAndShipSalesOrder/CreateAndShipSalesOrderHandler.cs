using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.CreateAndShipSalesOrder;

public class CreateAndShipSalesOrderHandler : IRequestHandler<CreateAndShipSalesOrderCommand, Result<Guid>>
{
    private const decimal VOLUME_EPSILON = 0.001m;
    private const string ERR_ITEM_NOT_SELLABLE = "SALES.ITEM_NOT_SELLABLE";

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateAndShipSalesOrderHandler> _logger;

    public CreateAndShipSalesOrderHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        ILogger<CreateAndShipSalesOrderHandler> logger)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateAndShipSalesOrderCommand request, CancellationToken cancellationToken)
    {
        if (request.CustomerId == Guid.Empty || request.WarehouseId == Guid.Empty || request.Items.Count == 0)
        {
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));
        }

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

        if (customer is null)
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        var organization = await _dbContext.Organizations
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == _tenantContext.TenantId, cancellationToken);

        var discountPolicy = organization?.GetDiscountPolicy() ?? SalesDiscountPolicy.Default();

        var nowUtc = DateTime.UtcNow;
        var activePromos = await _dbContext.SalesPromos
            .AsNoTracking()
            .Where(p => p.IsActive && p.StartsAtUtc <= nowUtc && p.EndsAtUtc >= nowUtc)
            .ToListAsync(cancellationToken);

        var order = SalesOrder.Create(_tenantContext.TenantId, request.CustomerId, request.WarehouseId);

        var lotIds = request.Items.Select(i => i.StockLotId).ToList();

        var stockLots = await _dbContext.StockLots
            .Include(s => s.StorageLocations)
            .Include(s => s.Items)
            .Where(s => lotIds.Contains(s.Id) && s.IsActive)
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        var productIds = stockLots.Values.Select(l => l.ItemId).Distinct().ToList();
        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var allStorageLocationIds = stockLots.Values
            .SelectMany(l => l.StorageLocations)
            .Select(sl => sl.StorageLocationId)
            .Distinct()
            .ToList();

        var storageLocations = await _dbContext.StorageLocations
            .Where(sl => allStorageLocationIds.Contains(sl.Id))
            .ToDictionaryAsync(sl => sl.Id, cancellationToken);

        foreach (var item in request.Items)
        {
            if (!stockLots.TryGetValue(item.StockLotId, out var lot))
            {
                return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Inventory.STOCK_LOT_NOT_FOUND));
            }

            if (!products.TryGetValue(lot.ItemId, out var product) || product.IsSemiFinished)
            {
                return Result.Failure<Guid>(Error.Validation(ERR_ITEM_NOT_SELLABLE));
            }

            var unsoldItems = lot.Items.Where(i => !i.IsSold).ToList();
            decimal shippedQuantity;

            if (unsoldItems.Count > 0)
            {
                if (item.StockLotItemIds is null || item.StockLotItemIds.Count == 0)
                {
                    return Result.Failure<Guid>(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));
                }

                try
                {
                    shippedQuantity = lot.ShipSpecificItems(item.StockLotItemIds);
                }
                catch (InvalidOperationException)
                {
                    return Result.Failure<Guid>(Error.Validation(ErrorCodes.Sales.INSUFFICIENT_PRODUCT_STOCK));
                }
            }
            else
            {
                if (lot.Quantity < item.Quantity)
                {
                    return Result.Failure<Guid>(Error.Validation(ErrorCodes.Sales.INSUFFICIENT_PRODUCT_STOCK));
                }

                shippedQuantity = item.Quantity;
                lot.AdjustQuantity(-shippedQuantity);
            }

            var lineDiscount = DiscountCalculator.CalculateForLine(
                customer,
                discountPolicy,
                product.DiscountPercentage,
                activePromos,
                lot.ItemId,
                request.ManualDiscountPercentage,
                item.ManualDiscountPercentage);

            if (lineDiscount.IsManualOverride)
            {
                _logger.LogWarning(
                    "SALES_LINE_DISCOUNT_OVERRIDE: OrderId={OrderId}, StockLotId={StockLotId}, DiscountPct={DiscountPct}, UnitPrice={UnitPrice}, UserId={UserId}, UserEmail={UserEmail}",
                    order.Id,
                    lot.Id,
                    lineDiscount.DiscountPercentage,
                    item.UnitPrice,
                    _tenantContext.UserId,
                    _tenantContext.UserEmail);
            }

            order.AddItem(
                lot.Id,
                shippedQuantity,
                item.UnitPrice,
                lineDiscount.DiscountPercentage,
                lineDiscount.Source,
                lot.ItemId);

            if (lot.StorageLocations.Count > 0)
            {
                decimal remainingToFree = shippedQuantity;

                foreach (var stockLocation in lot.StorageLocations.ToList())
                {
                    if (remainingToFree <= 0) break;

                    if (storageLocations.TryGetValue(stockLocation.StorageLocationId, out var location))
                    {
                        decimal amountToFree = Math.Min(stockLocation.AllocatedQuantity, remainingToFree);

                        location.AddVolume(-amountToFree);
                        stockLocation.UpdateQuantity(stockLocation.AllocatedQuantity - amountToFree);

                        if (location.CurrentVolume <= VOLUME_EPSILON)
                        {
                            location.ClearVolume();
                        }

                        remainingToFree -= amountToFree;
                    }
                }
            }
        }

        order.Ship();

        var shipmentCheck = customer.ValidateShipmentAllowed(order.TotalAmount);
        if (shipmentCheck.IsFailure)
        {
            return Result.Failure<Guid>(shipmentCheck.Error);
        }

        customer.RegisterOrderPurchase(order.TotalAmount);

        if (request.FulfillPreOrderId.HasValue && request.FulfillPreOrderId.Value != Guid.Empty)
        {
            var preOrder = await _dbContext.SalesOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == request.FulfillPreOrderId.Value, cancellationToken);

            if (preOrder != null)
            {
                var shippedByProductId = order.Items
                    .GroupBy(i => i.ProductId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

                preOrder.ApplyFulfillment(shippedByProductId);
            }
        }

        _dbContext.SalesOrders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(order.Id);
    }
}