namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Promos.GetSalesPromos;

public sealed record SalesPromoDto(
    Guid Id,
    string Name,
    decimal DiscountPercentage,
    Guid? ProductId,
    string? ProductName,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    bool IsActive
);