namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.ManageSubscription;

public record ManageSubscriptionRequest(
    string PlanCode,
    int AddDays,
    bool IsActive
);