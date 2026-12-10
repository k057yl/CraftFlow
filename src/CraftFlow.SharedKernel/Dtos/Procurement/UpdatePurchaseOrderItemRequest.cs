namespace CraftFlow.SharedKernel.Dtos.Procurement;

public sealed record UpdatePurchaseOrderItemRequest(
    Guid RawMaterialId,
    decimal Quantity,
    decimal UnitPrice
);