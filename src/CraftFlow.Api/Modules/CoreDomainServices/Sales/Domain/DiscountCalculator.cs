namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public sealed record LineDiscountResult(
    decimal DiscountPercentage,
    string Source,
    bool IsManualOverride = false
);

public static class DiscountCalculator
{
    public const string SOURCE_NONE = "NONE";
    public const string SOURCE_PROMO = "PROMO";
    public const string SOURCE_COMBINED = "COMBINED";
    public const string SOURCE_PRODUCT = "PRODUCT";
    public const string SOURCE_PERSONAL = "PERSONAL";
    public const string SOURCE_CUMULATIVE = "CUMULATIVE";
    public const string SOURCE_MANUAL_OVERRIDE = "MANUAL_OVERRIDE";

    public static LineDiscountResult CalculateForLine(
        Customer customer,
        SalesDiscountPolicy policy,
        decimal productDiscountPercentage,
        IReadOnlyList<SalesPromo> activePromos,
        Guid productId,
        decimal manualOrderDiscountPercentage = 0m,
        decimal? manualLineDiscountPercentage = null)
    {
        if (manualLineDiscountPercentage.HasValue && manualLineDiscountPercentage.Value > 0m)
        {
            var overrideDiscount = Math.Clamp(manualLineDiscountPercentage.Value, 0m, 100m);
            return new LineDiscountResult(overrideDiscount, SOURCE_MANUAL_OVERRIDE, IsManualOverride: true);
        }

        var personal = Math.Clamp(customer.PersonalDiscountPercentage, 0m, 100m);
        var productDiscount = Math.Clamp(productDiscountPercentage, 0m, 100m);
        var manual = Math.Clamp(manualOrderDiscountPercentage, 0m, 100m);

        var cumulative = policy.CumulativeTiers
            .Where(t => customer.TotalSpentAmount >= t.MinTotalSpent)
            .OrderByDescending(t => t.DiscountPercentage)
            .Select(t => t.DiscountPercentage)
            .FirstOrDefault();
        cumulative = Math.Clamp(cumulative, 0m, 100m);

        var bestPromo = activePromos
            .Where(p => p.ProductId == null || p.ProductId == productId)
            .OrderByDescending(p => p.DiscountPercentage)
            .Select(p => p.DiscountPercentage)
            .FirstOrDefault();
        bestPromo = Math.Clamp(bestPromo, 0m, 100m);

        var effectivePromo = Math.Max(bestPromo, manual);

        decimal rawResult;
        string source;

        switch (policy.StackingMode)
        {
            case DiscountStackingMode.PromoOverridesAll when effectivePromo > 0m:
                rawResult = effectivePromo;
                source = SOURCE_PROMO;
                break;

            case DiscountStackingMode.SumWithCap:
                rawResult = personal + cumulative + productDiscount + effectivePromo;
                source = rawResult > 0m ? SOURCE_COMBINED : SOURCE_NONE;
                break;

            case DiscountStackingMode.MaxOnly:
            default:
                rawResult = Math.Max(
                    Math.Max(personal, cumulative),
                    Math.Max(productDiscount, effectivePromo));

                source = rawResult == 0m ? SOURCE_NONE
                    : rawResult == effectivePromo ? SOURCE_PROMO
                    : rawResult == productDiscount ? SOURCE_PRODUCT
                    : rawResult == personal ? SOURCE_PERSONAL
                    : SOURCE_CUMULATIVE;
                break;
        }

        var cap = Math.Clamp(policy.MaxTotalDiscountPercentage, 0m, 100m);
        var finalDiscount = Math.Min(rawResult, cap);

        return new LineDiscountResult(finalDiscount, source);
    }
}