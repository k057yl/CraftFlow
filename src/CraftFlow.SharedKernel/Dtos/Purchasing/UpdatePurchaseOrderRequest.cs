namespace CraftFlow.SharedKernel.Dtos.Purchasing;

public sealed record UpdatePurchaseOrderRequest(
    Guid SupplierId,
    Guid WarehouseId,
    List<UpdatePurchaseOrderItemRequest> Items
);