using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.CancelPurchaseOrder;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.GetPurchaseOrders;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.ReceiveGoods;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.SubmitPurchaseOrder;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.UpdatePurchaseOrderDraft;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.CreateSupplier;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.GetSuppliers;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.ToggleSupplierActive;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Purchasing;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing;

public static class PurchasingEndpoints
{
    private const string MODULE_TAG = "Purchasing";
    private const string ROUTE_ID_PARAM = "{id:guid}";
    private const string SEGMENT_TOGGLE_ACTIVE = "toggle-active";
    private const string SEGMENT_SUBMIT = "submit";
    private const string SEGMENT_CANCEL = "cancel";

    public static void MapPurchasingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        // --- SUPPLIERS ---
        group.MapPost(ApiEndpoints.Purchasing.SUPPLIERS, async (CreateSupplierCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Purchasing.SUPPLIERS, async (bool? includeInactive, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSuppliersQuery(includeInactive == true), ct)).ToHttpResult());

        group.MapPut($"{ApiEndpoints.Purchasing.SUPPLIERS}/{ROUTE_ID_PARAM}", async (
            Guid id,
            Suppliers.UpdateSupplier.UpdateSupplierRequest request,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(request.ToCommand(id), ct)).ToHttpResult());

        group.MapPut($"{ApiEndpoints.Purchasing.SUPPLIERS}/{ROUTE_ID_PARAM}/{SEGMENT_TOGGLE_ACTIVE}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new ToggleSupplierActiveCommand(id), ct)).ToHttpResult());

        // --- PURCHASE ORDERS ---
        group.MapGet(ApiEndpoints.Purchasing.PURCHASE_ORDERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetPurchaseOrdersQuery(), ct)).ToHttpResult());

        group.MapPut($"{ApiEndpoints.Purchasing.PURCHASE_ORDERS}/{ROUTE_ID_PARAM}", async (
            Guid id,
            UpdatePurchaseOrderRequest request,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new UpdatePurchaseOrderDraftCommand(id, request.SupplierId, request.WarehouseId, request.Items), ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Purchasing.PURCHASE_ORDERS}/{ROUTE_ID_PARAM}/{SEGMENT_SUBMIT}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new SubmitPurchaseOrderCommand(id), ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Purchasing.PURCHASE_ORDERS}/{ROUTE_ID_PARAM}/{SEGMENT_CANCEL}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new CancelPurchaseOrderCommand(id), ct)).ToHttpResult());

        // --- RECEIVE GOODS ---
        group.MapPost(ApiEndpoints.Purchasing.PURCHASE_ORDERS_RECEIVE, async (ReceiveGoodsCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());
    }
}