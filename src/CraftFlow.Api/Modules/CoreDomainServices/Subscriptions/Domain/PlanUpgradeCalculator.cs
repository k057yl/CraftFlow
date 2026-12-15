namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;

public static class PlanUpgradeCalculator
{
    private const string TIER_STARTER = "STARTER";
    private const string TIER_STANDARD = "STANDARD";
    private const string TIER_PRO = "PRO";

    private const int WEIGHT_FREE = 0;
    private const int WEIGHT_STARTER = 1;
    private const int WEIGHT_STANDARD = 2;
    private const int WEIGHT_PRO = 4;

    private const char PLAN_CODE_SEPARATOR = '_';

    public static DateTime CalculateNewExpirationUtc(
        string? currentPlanCode,
        DateTime? currentExpiresAtUtc,
        string targetPlanCode,
        int daysToAdd,
        DateTime nowUtc)
    {
        double remainingDays = currentExpiresAtUtc.HasValue && currentExpiresAtUtc.Value > nowUtc
            ? (currentExpiresAtUtc.Value - nowUtc).TotalDays
            : 0;

        if (remainingDays <= 0 || string.IsNullOrWhiteSpace(currentPlanCode))
        {
            var directEnd = nowUtc.AddDays(daysToAdd);
            return directEnd < nowUtc ? nowUtc : directEnd;
        }

        int currentWeight = GetTierWeight(currentPlanCode);
        int targetWeight = GetTierWeight(targetPlanCode);

        double convertedRemainingDays;

        if (currentPlanCode.Equals(targetPlanCode, StringComparison.OrdinalIgnoreCase))
        {
            convertedRemainingDays = remainingDays;
        }
        else if (currentWeight == WEIGHT_FREE || targetWeight == WEIGHT_FREE)
        {
            convertedRemainingDays = 0;
        }
        else
        {
            convertedRemainingDays = remainingDays * ((double)currentWeight / targetWeight);
        }

        var resultDate = nowUtc.AddDays(convertedRemainingDays + daysToAdd);
        return resultDate < nowUtc ? nowUtc : resultDate;
    }

    private static int GetTierWeight(string planCode)
    {
        var suffix = planCode.Split(PLAN_CODE_SEPARATOR).LastOrDefault()?.ToUpperInvariant();
        return suffix switch
        {
            TIER_STARTER => WEIGHT_STARTER,
            TIER_STANDARD => WEIGHT_STANDARD,
            TIER_PRO => WEIGHT_PRO,
            _ => WEIGHT_FREE
        };
    }
}