using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.CancelPurchaseOrder;

public sealed class CancelPurchaseOrderHandler : IRequestHandler<CancelPurchaseOrderCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public CancelPurchaseOrderHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(CancelPurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.PurchaseOrders
            .FirstOrDefaultAsync(po => po.Id == request.PurchaseOrderId, cancellationToken);

        if (order is null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Procurement.PURCHASE_ORDER_NOT_FOUND));
        }

        if (order.Status == PurchaseOrderStatus.RECEIVED)
        {
            return Result.Failure(Error.Validation(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS));
        }

        order.Cancel();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}