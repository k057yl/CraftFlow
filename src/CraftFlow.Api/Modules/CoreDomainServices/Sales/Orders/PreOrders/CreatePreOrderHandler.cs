using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.PreOrders;

public sealed class CreatePreOrderHandler : IRequestHandler<CreatePreOrderCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CreatePreOrderHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(CreatePreOrderCommand request, CancellationToken cancellationToken)
    {
        if (request.CustomerId == Guid.Empty || request.WarehouseId == Guid.Empty || request.Items == null || request.Items.Count == 0)
        {
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));
        }

        var customer = await _dbContext.Customers
            .AsNoTracking()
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

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var order = SalesOrder.Create(
            _tenantContext.TenantId,
            request.CustomerId,
            request.WarehouseId,
            request.DesiredDeliveryDate,
            request.Notes);

        foreach (var item in request.Items.Where(i => i.ProductId != Guid.Empty && i.Quantity > 0m))
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                return Result.Failure<Guid>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

            var lineDiscount = DiscountCalculator.CalculateForLine(
                customer,
                discountPolicy,
                product.DiscountPercentage,
                activePromos,
                product.Id);

            order.AddPreOrderItem(
                product.Id,
                item.Quantity,
                Math.Max(0m, item.UnitPrice),
                lineDiscount.DiscountPercentage,
                lineDiscount.Source);
        }

        if (order.Items.Count == 0)
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));

        order.Confirm();

        _dbContext.SalesOrders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(order.Id);
    }
}