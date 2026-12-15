using CraftFlow.SharedKernel.Enums;

namespace CraftFlow.SharedKernel.Dtos.Subscriptions;

public record ModuleSubscriptionStatusDto(
    AppModule Module,
    bool IsConnected,
    string TierSuffix,
    string PlanName,
    DateTime? ExpiresAtUtc
);