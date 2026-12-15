using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using Stateless;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;

public class TenantSubscription : Entity, ITenantEntity
{
    private const int DEFAULT_TRIAL_DAYS = 14;

    public Guid TenantId { get; private set; }
    public Guid PlanId { get; private set; }
    public SubscriptionState State { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? ExpiresAtUtc { get; private set; }

    public SubscriptionPlan Plan { get; private set; } = null!;

    private readonly StateMachine<SubscriptionState, SubscriptionTrigger> _machine;

    private TenantSubscription()
    {
        _machine = new StateMachine<SubscriptionState, SubscriptionTrigger>(
            () => State,
            s => State = s
        );

        ConfigureStateMachine();
    }

    public static TenantSubscription Create(Guid tenantId, Guid planId, DateTime? expiresAtUtc = null)
    {
        return new TenantSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PlanId = planId,
            State = SubscriptionState.ACTIVE,
            StartedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = expiresAtUtc
        };
    }

    public static TenantSubscription CreateTrial(Guid tenantId, Guid planId, int trialDays = DEFAULT_TRIAL_DAYS)
    {
        return new TenantSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PlanId = planId,
            State = SubscriptionState.TRIAL,
            StartedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(trialDays)
        };
    }

    public static TenantSubscription CreateFree(Guid tenantId, Guid planId)
    {
        return Create(tenantId, planId, null);
    }

    private void ConfigureStateMachine()
    {
        _machine.Configure(SubscriptionState.ACTIVE)
            .PermitReentry(SubscriptionTrigger.ACTIVATE)
            .Permit(SubscriptionTrigger.SUSPEND, SubscriptionState.SUSPENDED)
            .Permit(SubscriptionTrigger.EXPIRE, SubscriptionState.EXPIRED)
            .Permit(SubscriptionTrigger.CANCEL, SubscriptionState.CANCELLED);

        _machine.Configure(SubscriptionState.TRIAL)
            .Permit(SubscriptionTrigger.ACTIVATE, SubscriptionState.ACTIVE)
            .Permit(SubscriptionTrigger.EXPIRE, SubscriptionState.EXPIRED)
            .Permit(SubscriptionTrigger.CANCEL, SubscriptionState.CANCELLED);

        _machine.Configure(SubscriptionState.SUSPENDED)
            .Permit(SubscriptionTrigger.ACTIVATE, SubscriptionState.ACTIVE)
            .Permit(SubscriptionTrigger.CANCEL, SubscriptionState.CANCELLED);

        _machine.Configure(SubscriptionState.EXPIRED)
            .Permit(SubscriptionTrigger.RENEW, SubscriptionState.ACTIVE)
            .Permit(SubscriptionTrigger.CANCEL, SubscriptionState.CANCELLED);

        _machine.Configure(SubscriptionState.CANCELLED)
            .Ignore(SubscriptionTrigger.CANCEL);
    }

    public void Activate(DateTime expiresAtUtc)
    {
        EnsureCanFire(SubscriptionTrigger.ACTIVATE);
        _machine.Fire(SubscriptionTrigger.ACTIVATE);
        ExpiresAtUtc = expiresAtUtc;
    }

    public void ChangePlan(Guid newPlanId)
    {
        PlanId = newPlanId;
    }

    public void Extend(DateTime newExpirationDateUtc)
    {
        ExpiresAtUtc = newExpirationDateUtc;

        if (State == SubscriptionState.EXPIRED && _machine.CanFire(SubscriptionTrigger.RENEW))
        {
            _machine.Fire(SubscriptionTrigger.RENEW);
        }
    }

    public void Expire()
    {
        EnsureCanFire(SubscriptionTrigger.EXPIRE);
        _machine.Fire(SubscriptionTrigger.EXPIRE);
    }

    public void Cancel()
    {
        EnsureCanFire(SubscriptionTrigger.CANCEL);
        _machine.Fire(SubscriptionTrigger.CANCEL);
    }

    public void DowngradeToFree(Guid freePlanId)
    {
        PlanId = freePlanId;
        ExpiresAtUtc = null;

        if (State == SubscriptionState.TRIAL && _machine.CanFire(SubscriptionTrigger.ACTIVATE))
        {
            _machine.Fire(SubscriptionTrigger.ACTIVATE);
        }
        else if (State == SubscriptionState.EXPIRED && _machine.CanFire(SubscriptionTrigger.RENEW))
        {
            _machine.Fire(SubscriptionTrigger.RENEW);
        }
    }

    private void EnsureCanFire(SubscriptionTrigger trigger)
    {
        if (!_machine.CanFire(trigger))
        {
            throw new InvalidOperationException(ErrorCodes.Saas.SUBSCRIPTION_EXPIRED);
        }
    }
}