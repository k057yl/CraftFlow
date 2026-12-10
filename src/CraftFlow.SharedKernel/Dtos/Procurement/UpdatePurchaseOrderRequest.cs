namespace CraftFlow.SharedKernel.Dtos.Procurement;

public sealed record UpdatePurchaseOrderRequest(
    Guid SupplierId,
    Guid WarehouseId,
    List<UpdatePurchaseOrderItemRequest> Items
);