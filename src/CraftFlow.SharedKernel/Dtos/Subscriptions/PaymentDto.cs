namespace CraftFlow.SharedKernel.Dtos.Subscriptions;

public record PaymentDto(
    Guid Id,
    DateTime CreatedAtUtc,
    string PlanCode,
    int DaysAdded,
    string Description
);