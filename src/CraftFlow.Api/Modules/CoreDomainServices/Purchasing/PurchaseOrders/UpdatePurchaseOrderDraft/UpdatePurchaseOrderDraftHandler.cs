using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.UpdatePurchaseOrderDraft;

public sealed class UpdatePurchaseOrderDraftHandler : IRequestHandler<UpdatePurchaseOrderDraftCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public UpdatePurchaseOrderDraftHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(UpdatePurchaseOrderDraftCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.PurchaseOrders
            .Include(po => po.Items)
            .FirstOrDefaultAsync(po => po.Id == request.PurchaseOrderId, cancellationToken);

        if (order is null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Procurement.PURCHASE_ORDER_NOT_FOUND));
        }

        if (order.Status != PurchaseOrderStatus.DRAFT)
        {
            return Result.Failure(Error.Validation(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS));
        }

        _dbContext.PurchaseOrderItems.RemoveRange(order.Items);

        order.UpdateDraft(
            request.SupplierId,
            request.WarehouseId,
            request.Items.Select(x => (x.RawMaterialId, x.Quantity, x.UnitPrice))
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}