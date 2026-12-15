namespace CraftFlow.SharedKernel.Dtos.Subscriptions;

public record SubscriptionPaymentDto(
    Guid Id,
    string PlanCode,
    int DaysAdded,
    string Description,
    DateTime CreatedAtUtc
);