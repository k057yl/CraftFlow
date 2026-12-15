using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Services;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Subscription;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.ApproveInvoice;

public class ApproveInvoiceHandler : IRequestHandler<ApproveInvoiceCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantEntitlementService _entitlementService;

    public ApproveInvoiceHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        ITenantEntitlementService entitlementService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
    }

    public async Task<Result<bool>> Handle(ApproveInvoiceCommand request, CancellationToken cancellationToken)
    {
        if (!_tenantContext.IsSuperAdmin)
        {
            return Result.Failure<bool>(Error.Validation(ErrorCodes.Auth.ACCESS_DENIED));
        }

        var invoice = await _dbContext.SubscriptionInvoices
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.Id == request.InvoiceId, cancellationToken);

        if (invoice == null || invoice.Status != InvoiceStatus.PENDING)
        {
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.Saas.INVOICE_NOT_FOUND_OR_PROCESSED));
        }

        var targetPlan = await _dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Code == invoice.PlanCode, cancellationToken);

        if (targetPlan == null)
        {
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.Saas.PLAN_NOT_FOUND));
        }

        var moduleSubscriptions = await _dbContext.TenantSubscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .Where(s => s.TenantId == invoice.TenantId && s.Plan.TargetModule == targetPlan.TargetModule)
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
            subscription = TenantSubscription.Create(invoice.TenantId, targetPlan.Id);
            if (invoice.DaysRequested > 0)
            {
                subscription.Activate(now.AddDays(invoice.DaysRequested));
            }
            _dbContext.TenantSubscriptions.Add(subscription);
        }
        else
        {
            var newExpires = PlanUpgradeCalculator.CalculateNewExpirationUtc(
                currentPlanCode: subscription.Plan?.Code,
                currentExpiresAtUtc: subscription.ExpiresAtUtc,
                targetPlanCode: targetPlan.Code,
                daysToAdd: invoice.DaysRequested,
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

        var payment = SubscriptionPayment.Create(
            invoice.TenantId,
            amount: invoice.Amount,
            planCode: targetPlan.Code,
            daysAdded: invoice.DaysRequested,
            description: $"{DomainConstants.Billing.PAYMENT_DESC_INVOICE_APPROVED}:{invoice.Id.ToString()[..8]}:{targetPlan.Code}"
        );
        _dbContext.SubscriptionPayments.Add(payment);

        invoice.Approve();

        await _dbContext.SaveChangesAsync(cancellationToken);

        _entitlementService.InvalidateCache(invoice.TenantId);

        return Result.Success(true);
    }
}