using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Procurement;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Procurement.Order.GetPurchaseOrders;

public sealed record GetPurchaseOrdersQuery : IRequest<Result<List<PurchaseOrderDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PROCUREMENT_VIEW;
}