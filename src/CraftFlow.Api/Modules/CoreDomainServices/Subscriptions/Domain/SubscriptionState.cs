namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;

public enum SubscriptionState
{
    TRIAL = 1,
    ACTIVE = 2,
    SUSPENDED = 3,
    EXPIRED = 4,
    CANCELLED = 5
}

public enum SubscriptionTrigger
{
    ACTIVATE = 1,
    SUSPEND = 2,
    EXPIRE = 3,
    CANCEL = 4,
    RENEW = 5
}