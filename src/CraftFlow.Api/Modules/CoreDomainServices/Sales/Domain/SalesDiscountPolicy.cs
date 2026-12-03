namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public enum DiscountStackingMode
{
    MaxOnly = 1,
    SumWithCap = 2,
    PromoOverridesAll = 3
}

public sealed record CumulativeDiscountTier(
    decimal MinTotalSpent,
    decimal DiscountPercentage
);

public sealed class SalesDiscountPolicy
{
    public DiscountStackingMode StackingMode { get; init; } = DiscountStackingMode.MaxOnly;
    public decimal MaxTotalDiscountPercentage { get; init; } = 30m;
    public List<CumulativeDiscountTier> CumulativeTiers { get; init; } =
    [
        new(20_000m, 3m),
        new(50_000m, 5m),
        new(100_000m, 10m)
    ];

    public static SalesDiscountPolicy Default() => new();
}