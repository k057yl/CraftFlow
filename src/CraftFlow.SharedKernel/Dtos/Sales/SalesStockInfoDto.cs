namespace CraftFlow.SharedKernel.Dtos.Sales;

public record SalesStockInfoDto(
    decimal Quantity,
    decimal UnitCost,
    decimal BasePrice
);