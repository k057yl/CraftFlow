namespace CraftFlow.SharedKernel.Dtos.Procurement;

public sealed record PurchaseOrderDto(
    Guid Id,
    Guid SupplierId,
    string SupplierName,
    Guid WarehouseId,
    string WarehouseName,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    List<PurchaseOrderItemDto> Items
);