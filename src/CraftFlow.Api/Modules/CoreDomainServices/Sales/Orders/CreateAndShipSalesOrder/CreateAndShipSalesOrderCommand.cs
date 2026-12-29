using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Sales;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.CreateAndShipSalesOrder;

public sealed record CreateAndShipSalesOrderCommand(
    Guid CustomerId,
    Guid WarehouseId,
    List<SalesOrderItemRequestDto> Items,
    decimal ManualDiscountPercentage = 0m,
    Guid? FulfillPreOrderId = null
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SALES_MANAGE;
}