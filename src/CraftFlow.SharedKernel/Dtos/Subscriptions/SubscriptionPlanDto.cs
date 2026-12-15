namespace CraftFlow.SharedKernel.Dtos.Subscriptions;

public record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name
);