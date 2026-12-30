using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Dtos.Sales;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Sales;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.GetPreOrders;

public sealed class GetPreOrdersHandler : IRequestHandler<GetPreOrdersQuery, Result<List<PreOrderDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetPreOrdersHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<PreOrderDto>>> Handle(GetPreOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = await _dbContext.SalesOrders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.Status == OrderState.DRAFT
                     || o.Status == OrderState.CONFIRMED
                     || o.Status == OrderState.PARTIALLY_SHIPPED)
            .ToListAsync(cancellationToken);

        var customers = await _dbContext.Customers
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        var warehouses = await _dbContext.Warehouses
            .AsNoTracking()
            .ToDictionaryAsync(w => w.Id, w => w.Name, cancellationToken);

        var products = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.UnitOfMeasure)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var result = orders
            .OrderBy(o => (o.DesiredDeliveryDate ?? o.CreatedAt).Date)
            .ThenByDescending(o => customers.TryGetValue(o.CustomerId, out var c) ? (int)c.Tier : 0)
            .Select(o =>
            {
                customers.TryGetValue(o.CustomerId, out var customer);

                return new PreOrderDto(
                    Id: o.Id,
                    CustomerId: o.CustomerId,
                    CustomerName: customer?.Name ?? string.Empty,
                    CustomerTier: customer?.Tier ?? CustomerTier.STANDARD,
                    CustomerChannel: customer?.Channel ?? SalesChannel.RETAIL,
                    CustomerPaymentTerms: customer?.PaymentTerms ?? PaymentTerms.ON_DELIVERY,
                    WarehouseId: o.WarehouseId,
                    WarehouseName: warehouses.GetValueOrDefault(o.WarehouseId, string.Empty),
                    Status: o.Status.ToString(),
                    CreatedAt: o.CreatedAt,
                    DesiredDeliveryDate: o.DesiredDeliveryDate,
                    Notes: o.Notes,
                    TotalAmount: o.TotalAmount,
                    Items: o.Items.Select(i =>
                    {
                        products.TryGetValue(i.ProductId, out var prod);
                        return new PreOrderItemDto(
                            Id: i.Id,
                            ProductId: i.ProductId,
                            ProductName: prod?.Name ?? string.Empty,
                            UnitCode: prod?.UnitOfMeasure?.Code ?? string.Empty,
                            OrderedQuantity: i.Quantity,
                            FulfilledQuantity: i.FulfilledQuantity,
                            RemainingQuantity: i.RemainingQuantity,
                            UnitPrice: i.UnitPrice,
                            DiscountPercentage: i.DiscountPercentage,
                            LineTotalAmount: i.LineTotalAmount);
                    }).ToList()
                );
            })
            .ToList();

        return Result.Success(result);
    }
}