using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Procurement;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Procurement.Order.UpdatePurchaseOrderDraft;

public sealed record UpdatePurchaseOrderDraftCommand(
    Guid PurchaseOrderId,
    Guid SupplierId,
    Guid WarehouseId,
    List<UpdatePurchaseOrderItemRequest> Items
) : IRequest<Result>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PROCUREMENT_RECEIVE;
}