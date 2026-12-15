using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Purchasing;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.GetPurchaseOrders;

public sealed record GetPurchaseOrdersQuery : IRequest<Result<List<PurchaseOrderDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PROCUREMENT_VIEW;
}