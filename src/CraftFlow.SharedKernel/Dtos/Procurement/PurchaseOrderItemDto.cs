namespace CraftFlow.SharedKernel.Dtos.Procurement;

public sealed record PurchaseOrderItemDto(
    Guid Id,
    Guid RawMaterialId,
    string RawMaterialName,
    string UnitOfMeasure,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal
);