using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Services;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.ConfirmPayment;

public class ConfirmSubscriptionPaymentHandler : IRequestHandler<ConfirmSubscriptionPaymentCommand, Result>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantEntitlementService _entitlementService;

    public ConfirmSubscriptionPaymentHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        ITenantEntitlementService entitlementService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
    }

    public async Task<Result> Handle(ConfirmSubscriptionPaymentCommand request, CancellationToken cancellationToken)
    {
        var targetTenantId = _tenantContext.IsSuperAdmin
            ? request.TargetTenantId ?? _tenantContext.TenantId
            : _tenantContext.TenantId;

        if (targetTenantId == Guid.Empty)
        {
            return Result.Failure(Error.Validation(ErrorCodes.General.INVALID_TENANT));
        }

        var plan = await _dbContext.Set<SubscriptionPlan>()
            .FirstOrDefaultAsync(p => p.Code == request.PlanCode, cancellationToken);

        if (plan == null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Saas.PLAN_NOT_FOUND));
        }

        var subscription = await _dbContext.Set<TenantSubscription>()
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == targetTenantId && s.Plan.TargetModule == plan.TargetModule, cancellationToken);

        var nowUtc = DateTime.UtcNow;

        if (subscription == null)
        {
            subscription = TenantSubscription.Create(targetTenantId, plan.Id);
            _dbContext.Set<TenantSubscription>().Add(subscription);
        }
        else
        {
            subscription.ChangePlan(plan.Id);
        }

        var baseDate = subscription.ExpiresAtUtc.HasValue && subscription.ExpiresAtUtc.Value > nowUtc
            ? subscription.ExpiresAtUtc.Value
            : nowUtc;

        var newExpirationUtc = baseDate.AddDays(request.Days);
        subscription.Activate(newExpirationUtc);

        var payment = SubscriptionPayment.Create(
            targetTenantId,
            amount: DomainConstants.Billing.DEFAULT_ACTIVATION_PRICE,
            planCode: plan.Code,
            daysAdded: request.Days,
            description: $"{DomainConstants.Billing.PAYMENT_DESC_PLAN_ACTIVATED}:{plan.Code}"
        );

        _dbContext.Set<SubscriptionPayment>().Add(payment);

        await _dbContext.SaveChangesAsync(cancellationToken);

        _entitlementService.InvalidateCache(targetTenantId);

        return Result.Success();
    }
}