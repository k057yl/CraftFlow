namespace CraftFlow.SharedKernel.Dtos.Purchasing;

public sealed record UpdatePurchaseOrderItemRequest(
    Guid RawMaterialId,
    decimal Quantity,
    decimal UnitPrice
);