using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.ExtendSubscription;

public class ExtendSubscriptionHandler : IRequestHandler<ExtendSubscriptionCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public ExtendSubscriptionHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> Handle(ExtendSubscriptionCommand request, CancellationToken cancellationToken)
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

        var subscription = await _dbContext.TenantSubscriptions
            .IgnoreQueryFilters()
            .Where(s => s.TenantId == request.OrganizationId)
            .OrderByDescending(s => s.ExpiresAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var now = DateTime.UtcNow;

        if (subscription == null)
        {
            var defaultPlan = await _dbContext.SubscriptionPlans
                .FirstOrDefaultAsync(p => p.Code == DomainConstants.Billing.DEFAULT_FREE_PLAN_CODE, cancellationToken)
                ?? await _dbContext.SubscriptionPlans.FirstOrDefaultAsync(cancellationToken);

            if (defaultPlan == null)
            {
                return Result.Failure<bool>(Error.NotFound(ErrorCodes.Saas.PLAN_NOT_FOUND));
            }

            subscription = TenantSubscription.Create(organization.Id, defaultPlan.Id);
            if (request.Days > 0)
            {
                subscription.Activate(now.AddDays(request.Days));
            }

            _dbContext.TenantSubscriptions.Add(subscription);
        }
        else
        {
            var baseDate = subscription.ExpiresAtUtc.HasValue && subscription.ExpiresAtUtc.Value > now
                ? subscription.ExpiresAtUtc.Value
                : now;

            subscription.Extend(baseDate.AddDays(request.Days));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(true);
    }
}