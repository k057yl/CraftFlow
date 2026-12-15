using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.SubmitPurchaseOrder;

public sealed class SubmitPurchaseOrderHandler : IRequestHandler<SubmitPurchaseOrderCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public SubmitPurchaseOrderHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(SubmitPurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.PurchaseOrders
            .FirstOrDefaultAsync(po => po.Id == request.PurchaseOrderId, cancellationToken);

        if (order is null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Procurement.PURCHASE_ORDER_NOT_FOUND));
        }

        if (order.Status != PurchaseOrderStatus.DRAFT)
        {
            return Result.Failure(Error.Validation(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS));
        }

        order.Submit();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}