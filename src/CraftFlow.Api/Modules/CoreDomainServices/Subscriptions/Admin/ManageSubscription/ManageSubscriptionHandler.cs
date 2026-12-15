using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.ManageSubscription;

public class ManageSubscriptionHandler : IRequestHandler<ManageSubscriptionCommand, Result<bool>>
{
    private const decimal MANUAL_ADJUSTMENT_AMOUNT = 0m;

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public ManageSubscriptionHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> Handle(ManageSubscriptionCommand request, CancellationToken cancellationToken)
    {
        if (!_tenantContext.IsSuperAdmin)
        {
            return Result.Failure<bool>(Error.Validation(ErrorCodes.Auth.INVALID_CREDENTIALS));
        }

        var organization = await _dbContext.Organizations
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.Id == request.OrganizationId, cancellationToken);

        if (organization == null)
        {
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.Auth.USER_NOT_FOUND));
        }

        if (request.IsActive) organization.Activate();
        else organization.Deactivate();

        var targetPlan = await _dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Code == request.PlanCode.ToUpperInvariant(), cancellationToken);

        if (targetPlan == null)
        {
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.Saas.PLAN_NOT_FOUND));
        }

        var moduleSubscriptions = await _dbContext.TenantSubscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .Where(s => s.TenantId == request.OrganizationId && s.Plan.TargetModule == targetPlan.TargetModule)
            .OrderByDescending(s => s.ExpiresAtUtc)
            .ToListAsync(cancellationToken);

        var subscription = moduleSubscriptions.FirstOrDefault();

        if (moduleSubscriptions.Count > 1)
        {
            _dbContext.TenantSubscriptions.RemoveRange(moduleSubscriptions.Skip(1));
        }

        var now = DateTime.UtcNow;

        if (subscription == null)
        {
            subscription = TenantSubscription.Create(organization.Id, targetPlan.Id);
            if (request.AddDays > 0)
            {
                subscription.Activate(now.AddDays(request.AddDays));
            }
            _dbContext.TenantSubscriptions.Add(subscription);
        }
        else
        {
            var newExpires = PlanUpgradeCalculator.CalculateNewExpirationUtc(
                currentPlanCode: subscription.Plan?.Code,
                currentExpiresAtUtc: subscription.ExpiresAtUtc,
                targetPlanCode: targetPlan.Code,
                daysToAdd: request.AddDays,
                nowUtc: now
            );

            subscription.ChangePlan(targetPlan.Id);

            if (subscription.State == SubscriptionState.TRIAL || subscription.State == SubscriptionState.SUSPENDED)
            {
                subscription.Activate(newExpires);
            }
            else
            {
                subscription.Extend(newExpires);
            }
        }

        if (request.AddDays != 0)
        {
            var actionCode = request.AddDays > 0
                ? DomainConstants.Billing.PAYMENT_DESC_EXTENDED
                : DomainConstants.Billing.PAYMENT_DESC_DAYS_ADJUSTED;

            var paymentRecord = SubscriptionPayment.Create(
                organization.Id,
                amount: MANUAL_ADJUSTMENT_AMOUNT,
                planCode: targetPlan.Code,
                daysAdded: request.AddDays,
                description: $"{actionCode}:{targetPlan.Code}"
            );

            _dbContext.SubscriptionPayments.Add(paymentRecord);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(true);
    }
}