namespace CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;

public record TopProductSalesDto(
    string ProductName,
    decimal TotalQuantitySold,
    decimal TotalRevenue
);