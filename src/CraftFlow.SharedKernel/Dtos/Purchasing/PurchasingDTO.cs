using CraftFlow.SharedKernel.Enums.Common;

namespace CraftFlow.SharedKernel.Dtos.Purchasing;

public record CreateSupplierRequest(
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    PaymentTerms PaymentTerms = PaymentTerms.ON_DELIVERY,
    decimal CreditLimit = 0m,
    int MaxOpenInvoices = 0,
    BlockMode BlockMode = BlockMode.NONE,
    string? BlockReason = null
);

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

public sealed record PurchaseOrderItemDto(
    Guid Id,
    Guid RawMaterialId,
    string RawMaterialName,
    string UnitOfMeasure,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal
);

public record RawMaterialLookupDto(Guid Id, string Name, string UnitOfMeasureCode);

public sealed record ReceiveGoodsRequest(Guid PurchaseOrderId);

public record SupplierDto(
    Guid Id,
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    bool IsActive,
    PaymentTerms PaymentTerms = PaymentTerms.ON_DELIVERY,
    decimal DebtAmount = 0m,
    decimal CreditLimit = 0m,
    int OpenInvoicesCount = 0,
    int MaxOpenInvoices = 0,
    BlockMode BlockMode = BlockMode.NONE,
    string? BlockReason = null
);

public sealed record UpdatePurchaseOrderItemRequest(
    Guid RawMaterialId,
    decimal Quantity,
    decimal UnitPrice
);

public sealed record UpdatePurchaseOrderRequest(
    Guid SupplierId,
    Guid WarehouseId,
    List<UpdatePurchaseOrderItemRequest> Items
);

public record UpdateSupplierRequest(
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    PaymentTerms PaymentTerms = PaymentTerms.ON_DELIVERY,
    decimal CreditLimit = 0m,
    int MaxOpenInvoices = 0,
    BlockMode BlockMode = BlockMode.NONE,
    string? BlockReason = null
);