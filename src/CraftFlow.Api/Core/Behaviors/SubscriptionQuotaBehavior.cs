using CraftFlow.Api.Core.Constants;
using CraftFlow.Api.Core.Enums;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Services;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CraftFlow.Api.Core.Behaviors;

public sealed class SubscriptionQuotaBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    private const int UNLIMITED_QUOTA = -1;
    private const int CACHE_EXPIRATION_MINUTES = 15;

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantEntitlementService _entitlementService;
    private readonly IMemoryCache _cache;

    public SubscriptionQuotaBehavior(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        ITenantEntitlementService entitlementService,
        IMemoryCache cache)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
        _cache = cache;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is not IRequireQuotaValidation quotaRequest)
        {
            return await next();
        }

        var tenantId = _tenantContext.TenantId;
        if (tenantId == Guid.Empty || _tenantContext.IsSuperAdmin)
        {
            return await next();
        }

        var targetModule = request is IRequireModule moduleRequest
            ? moduleRequest.RequiredModule
            : AppModule.NONE;

        var isQuotaExceeded = quotaRequest.QuotaType switch
        {
            QuotaType.MONTHLY_BATCHES => await CheckMonthlyBatchesQuotaAsync(
                tenantId,
                await _entitlementService.GetMaxMonthlyBatchesAsync(targetModule, cancellationToken),
                cancellationToken),

            QuotaType.CHAMBER_COUNT => await CheckCountQuotaAsync<CheeseAgingChamber>(
                tenantId,
                await _entitlementService.GetMaxChambersAsync(targetModule, cancellationToken),
                cancellationToken),

            QuotaType.WAREHOUSES_COUNT => await CheckCountQuotaAsync<Warehouse>(
                tenantId,
                await _entitlementService.GetMaxWarehousesAsync(cancellationToken),
                cancellationToken),

            QuotaType.USERS_COUNT => await CheckCountQuotaAsync<OrganizationMember>(
                tenantId,
                await _entitlementService.GetMaxUsersAsync(cancellationToken),
                cancellationToken),

            _ => false
        };

        if (isQuotaExceeded)
        {
            return ResultFactory.CreateFailure<TResponse>(Error.Validation(ErrorCodes.Saas.QUOTA_EXCEEDED));
        }

        return await next();
    }

    private async Task<bool> CheckMonthlyBatchesQuotaAsync(Guid tenantId, int maxAllowed, CancellationToken ct)
    {
        if (maxAllowed == UNLIMITED_QUOTA) return false;
        if (maxAllowed <= 0) return true;

        var cacheKey = SecurityConstants.CacheKeys.QuotaBatches(_tenantContext.TenantId, DateTime.UtcNow);
        _cache.Remove(cacheKey);

        var currentCount = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(CACHE_EXPIRATION_MINUTES);

            var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            return await _dbContext.Set<CheeseBatch>()
                .AsNoTracking()
                .CountAsync(b => b.TenantId == tenantId && b.StartedAt >= startOfMonth, ct);
        });

        return currentCount >= maxAllowed;
    }

    private async Task<bool> CheckCountQuotaAsync<TEntity>(Guid tenantId, int maxAllowed, CancellationToken ct)
        where TEntity : class, ITenantEntity
    {
        if (maxAllowed == UNLIMITED_QUOTA) return false;
        if (maxAllowed <= 0) return true;

        var cacheKey = SecurityConstants.CacheKeys.QuotaCount<TEntity>(tenantId);

        var currentCount = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(CACHE_EXPIRATION_MINUTES);

            return await _dbContext.Set<TEntity>()
                .AsNoTracking()
                .CountAsync(e => e.TenantId == tenantId, ct);
        });

        return currentCount >= maxAllowed;
    }
}