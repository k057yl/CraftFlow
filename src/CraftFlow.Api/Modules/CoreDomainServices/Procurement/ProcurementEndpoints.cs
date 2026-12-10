using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Order.CancelPurchaseOrder;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Order.GetPurchaseOrders;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Order.PurchaseOrders;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Order.SubmitPurchaseOrder;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Order.UpdatePurchaseOrderDraft;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Suppliers.CreateSupplier;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Suppliers.GetSuppliers;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Suppliers.ToggleSupplierActive;
using CraftFlow.Api.Modules.CoreDomainServices.Procurement.Suppliers.UpdateSupplier;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Procurement;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Procurement;

public static class ProcurementEndpoints
{
    private const string TAG_PROCUREMENT = "Procurement";
    private const string ROUTE_ID_PARAM = "{id:guid}";
    private const string SEGMENT_TOGGLE_ACTIVE = "toggle-active";
    private const string SEGMENT_SUBMIT = "submit";
    private const string SEGMENT_CANCEL = "cancel";

    public static void MapProcurementEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(TAG_PROCUREMENT)
            .RequireAuthorization();

        // --- SUPPLIERS ---
        group.MapPost(ProcurementConstants.SUPPLIERS, async (CreateSupplierCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ProcurementConstants.SUPPLIERS, async (bool? includeInactive, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSuppliersQuery(includeInactive == true), ct)).ToHttpResult());

        group.MapPut($"{ProcurementConstants.SUPPLIERS}/{ROUTE_ID_PARAM}", async (
            Guid id,
            UpdateSupplierRequest request,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(request.ToCommand(id), ct)).ToHttpResult());

        group.MapPut($"{ProcurementConstants.SUPPLIERS}/{ROUTE_ID_PARAM}/{SEGMENT_TOGGLE_ACTIVE}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new ToggleSupplierActiveCommand(id), ct)).ToHttpResult());

        // --- PURCHASE ORDERS ---
        group.MapGet(ProcurementConstants.PURCHASE_ORDERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetPurchaseOrdersQuery(), ct)).ToHttpResult());

        group.MapPut($"{ProcurementConstants.PURCHASE_ORDERS}/{ROUTE_ID_PARAM}", async (
            Guid id,
            UpdatePurchaseOrderRequest request,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new UpdatePurchaseOrderDraftCommand(id, request.SupplierId, request.WarehouseId, request.Items), ct)).ToHttpResult());

        group.MapPost($"{ProcurementConstants.PURCHASE_ORDERS}/{ROUTE_ID_PARAM}/{SEGMENT_SUBMIT}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new SubmitPurchaseOrderCommand(id), ct)).ToHttpResult());

        group.MapPost($"{ProcurementConstants.PURCHASE_ORDERS}/{ROUTE_ID_PARAM}/{SEGMENT_CANCEL}", async (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new CancelPurchaseOrderCommand(id), ct)).ToHttpResult());

        // --- RECEIVE GOODS / STOCK LOTS ---
        group.MapPost(ProcurementConstants.PURCHASE_ORDERS_RECEIVE, async (ReceiveGoodsCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());
    }
}