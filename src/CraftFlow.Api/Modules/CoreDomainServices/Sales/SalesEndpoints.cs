using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.CreateCustomer;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.GetCustomers;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.UpdateCustomer;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Discounts.GetDiscountPolicy;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Discounts.UpdateDiscountPolicy;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.CancelPreOrder;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.CreateAndShipSalesOrder;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.GetPreOrders;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Orders.PreOrders;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Promos.CreateSalesPromo;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Promos.GetSalesPromos;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Stock.GetSalesStockInfo;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Stock.GetStockLotDetails;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales;

public static class SalesEndpoints
{
    private const string MODULE_TAG = "Sales";

    public static void MapSalesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapPost(ApiEndpoints.Sales.CUSTOMERS, async (CreateCustomerCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Sales.CUSTOMERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetCustomersQuery(), ct)).ToHttpResult());

        group.MapPut(ApiEndpoints.Sales.CUSTOMER_BY_ID, async (Guid id, UpdateCustomerCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command with { Id = id }, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Sales.DISCOUNT_POLICY, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSalesDiscountPolicyQuery(), ct)).ToHttpResult());

        group.MapPut(ApiEndpoints.Sales.DISCOUNT_POLICY, async (UpdateSalesDiscountPolicyCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Sales.PROMOS, async (CreateSalesPromoCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Sales.PROMOS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSalesPromosQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Sales.ORDERS_SHIP, async (CreateAndShipSalesOrderCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Sales.STOCK_INFO, async (Guid warehouseId, Guid productId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSalesStockInfoQuery(warehouseId, productId), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Sales.STOCK_LOT_DETAILS, async (Guid lotId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetStockLotDetailsQuery(lotId), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Sales.PRE_ORDERS, async (CreatePreOrderCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Sales.PRE_ORDERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetPreOrdersQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Sales.PRE_ORDER_CANCEL, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new CancelPreOrderCommand(id), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Sales.ORDERS_SHIP, async (CreateAndShipSalesOrderCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());
    }
}