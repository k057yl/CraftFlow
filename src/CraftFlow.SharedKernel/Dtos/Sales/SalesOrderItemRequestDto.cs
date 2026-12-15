namespace CraftFlow.SharedKernel.Dtos.Sales;

public sealed record SalesOrderItemRequestDto(
    Guid StockLotId,
    decimal Quantity,
    decimal UnitPrice,
    List<Guid>? StockLotItemIds = null,
    decimal? ManualDiscountPercentage = null
);