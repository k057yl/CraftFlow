using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Services;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Subscription;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.GetMyOverview;

public class GetMySubscriptionOverviewHandler : IRequestHandler<GetMySubscriptionOverviewQuery, Result<MySubscriptionOverviewDto>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly SubscriptionLifecycleService _lifecycleService;

    public GetMySubscriptionOverviewHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        SubscriptionLifecycleService lifecycleService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _lifecycleService = lifecycleService;
    }

    public async Task<Result<MySubscriptionOverviewDto>> Handle(GetMySubscriptionOverviewQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;

        await _lifecycleService.DowngradeExpiredModulesAsync(tenantId, cancellationToken);

        var now = DateTime.UtcNow;

        var subscriptions = await _dbContext.TenantSubscriptions
            .AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var activeSubs = subscriptions
            .Where(s => !s.ExpiresAtUtc.HasValue || s.ExpiresAtUtc.Value > now)
            .ToList();

        var activeModules = AppModule.NONE;
        var effectiveFeatures = PlanFeatures.NONE;

        foreach (var sub in activeSubs)
        {
            activeModules |= sub.Plan.TargetModule;
            effectiveFeatures |= sub.Plan.Features;
        }

        var allModules = new[]
        {
            AppModule.CHEESE_MAKING,
            AppModule.BREWERY,
            AppModule.MEAT_PROCESSING,
            AppModule.FERMENTATION
        };

        var moduleStatuses = allModules.Select(mod =>
        {
            var sub = activeSubs
                .Where(s => s.Plan.TargetModule == mod)
                .OrderByDescending(s => s.ExpiresAtUtc ?? DateTime.MaxValue)
                .FirstOrDefault();

            if (sub == null)
            {
                return new ModuleSubscriptionStatusDto(
                    mod,
                    false,
                    string.Empty,
                    DomainConstants.Billing.MODULE_NOT_CONNECTED_CODE,
                    null);
            }

            var suffix = sub.Plan.Code.Split('_').LastOrDefault() ?? string.Empty;
            return new ModuleSubscriptionStatusDto(mod, true, suffix, sub.Plan.Name, sub.ExpiresAtUtc);
        }).ToList();

        var payments = await _dbContext.SubscriptionPayments
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new SubscriptionPaymentDto(
                p.Id,
                p.PlanCode,
                p.DaysAdded,
                p.Description,
                p.CreatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        var paidSubs = activeSubs
            .Where(s => s.ExpiresAtUtc.HasValue)
            .ToList();

        string badge = paidSubs.Count > 0
            ? DomainConstants.Billing.BADGE_ACTIVE_CODE
            : DomainConstants.Billing.BADGE_FREE_CODE;

        string plansSummary = paidSubs.Count > 0
            ? string.Join(", ", paidSubs.Select(s => s.Plan.Name))
            : DomainConstants.Billing.PLANS_NONE_CODE;

        DateTime? maxExpiration = paidSubs
            .Select(s => s.ExpiresAtUtc)
            .OrderByDescending(d => d)
            .FirstOrDefault();

        return Result.Success(new MySubscriptionOverviewDto(
            badge,
            plansSummary,
            maxExpiration,
            activeModules,
            effectiveFeatures,
            moduleStatuses,
            payments
        ));
    }
}