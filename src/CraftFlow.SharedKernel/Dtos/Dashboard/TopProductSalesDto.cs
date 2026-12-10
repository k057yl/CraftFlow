namespace CraftFlow.SharedKernel.Dtos.Dashboard;

public record TopProductSalesDto(
    string ProductName,
    decimal TotalQuantitySold,
    decimal TotalRevenue
);