using CraftFlow.Api.Core.Constants;
using CraftFlow.SharedKernel.Domain;
using Microsoft.Extensions.Caching.Memory;

namespace CraftFlow.Api.Core.Behaviors;

public static class QuotaCacheExtensions
{
    public static void InvalidateQuotaCache<TEntity>(this IMemoryCache cache, Guid tenantId)
        where TEntity : class, ITenantEntity
    {
        var cacheKey = SecurityConstants.CacheKeys.QuotaCount<TEntity>(tenantId);
        cache.Remove(cacheKey);
    }
}