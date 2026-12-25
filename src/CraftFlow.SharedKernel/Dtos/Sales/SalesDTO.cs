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
    decimal TotalSpentAmount = 0m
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