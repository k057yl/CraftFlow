using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Sales;

namespace CraftFlow.SharedKernel.Dtos.Sales;

public record CustomerDto(
    Guid Id,
    string Name,
    string? ContactPerson = null,
    string? Phone = null,
    string? Email = null,
    string? LegalName = null,
    string? TaxId = null,
    string? DeliveryAddress = null,
    string? Notes = null,
    decimal PersonalDiscountPercentage = 0m,
    decimal TotalSpentAmount = 0m,
    CustomerTier Tier = CustomerTier.STANDARD,
    SalesChannel Channel = SalesChannel.RETAIL,
    PaymentTerms PaymentTerms = PaymentTerms.ON_DELIVERY,
    decimal DebtAmount = 0m,
    decimal CreditLimit = 0m,
    int OpenInvoicesCount = 0,
    int MaxOpenInvoices = 0,
    BlockMode BlockMode = BlockMode.NONE,
    string? BlockReason = null
);

public sealed record LotItemDetailsDto(
    Guid Id,
    string ItemNumber,
    decimal CurrentWeight
);

public sealed record SalesOrderItemRequestDto(
    Guid StockLotId,
    decimal Quantity,
    decimal UnitPrice,
    List<Guid>? StockLotItemIds = null,
    decimal? ManualDiscountPercentage = null
);

public record SalesStockInfoDto(
    decimal Quantity,
    decimal UnitCost,
    decimal BasePrice
);

public sealed record StockLotDetailsDto(
    Guid StockLotId,
    string BatchNumber,
    string ProductName,
    decimal TotalQuantity,
    int UnitsCount,
    List<LotItemDetailsDto> Items
);

public sealed record CreatePreOrderItemDto(
    Guid ProductId,
    decimal Quantity,
    decimal UnitPrice
);

public sealed record CreatePreOrderRequestDto(
    Guid CustomerId,
    Guid WarehouseId,
    DateTime DesiredDeliveryDate,
    string? Notes,
    List<CreatePreOrderItemDto> Items
);

public sealed record PreOrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string UnitCode,
    decimal OrderedQuantity,
    decimal FulfilledQuantity,
    decimal RemainingQuantity,
    decimal UnitPrice,
    decimal DiscountPercentage,
    decimal LineTotalAmount
);

public sealed record PreOrderDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    CustomerTier CustomerTier,
    SalesChannel CustomerChannel,
    PaymentTerms CustomerPaymentTerms,
    Guid WarehouseId,
    string WarehouseName,
    string Status,
    DateTime CreatedAt,
    DateTime? DesiredDeliveryDate,
    string? Notes,
    decimal TotalAmount,
    List<PreOrderItemDto> Items
);