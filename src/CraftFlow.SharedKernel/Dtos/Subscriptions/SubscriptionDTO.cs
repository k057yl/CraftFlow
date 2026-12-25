using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Subscription;

namespace CraftFlow.SharedKernel.Dtos.Subscriptions;
public record ModuleSubscriptionStatusDto(
    AppModule Module,
    bool IsConnected,
    string TierSuffix,
    string PlanName,
    DateTime? ExpiresAtUtc
);

public record MySubscriptionOverviewDto(
    string StatusBadge,
    string ActivePlansSummary,
    DateTime? NearestExpirationUtc,
    AppModule ActiveModules,
    PlanFeatures EffectiveFeatures,
    List<ModuleSubscriptionStatusDto> Modules,
    List<SubscriptionPaymentDto> Payments
);

public record PaymentDto(
    Guid Id,
    DateTime CreatedAtUtc,
    string PlanCode,
    int DaysAdded,
    string Description
);

public record PendingInvoiceDto(
    Guid Id,
    Guid TenantId,
    string OrganizationName,
    string PlanCode,
    int DaysRequested,
    DateTime CreatedAtUtc
);

public record SubscriptionPaymentDto(
    Guid Id,
    string PlanCode,
    int DaysAdded,
    string Description,
    DateTime CreatedAtUtc
);

public record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name
);