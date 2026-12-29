using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Sales;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.GetPreOrders;

public sealed record GetPreOrdersQuery : IRequest<Result<List<PreOrderDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SALES_MANAGE;
}