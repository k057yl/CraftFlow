using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Sales;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.PreOrders;

public sealed record CreatePreOrderCommand(
    Guid CustomerId,
    Guid WarehouseId,
    DateTime DesiredDeliveryDate,
    string? Notes,
    List<CreatePreOrderItemDto> Items
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SALES_MANAGE;
}