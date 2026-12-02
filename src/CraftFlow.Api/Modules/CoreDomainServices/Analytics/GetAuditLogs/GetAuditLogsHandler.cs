using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Services;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Analytics;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Analytics.GetAuditLogs;

public sealed class GetAuditLogsQueryHandler : IRequestHandler<GetAuditLogsQuery, Result<List<AuditLogDto>>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantEntitlementService _entitlementService;

    public GetAuditLogsQueryHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        ITenantEntitlementService entitlementService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
    }

    public async Task<Result<List<AuditLogDto>>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        if (_tenantContext.Role != TenantRole.OWNER && !_tenantContext.IsSuperAdmin)
        {
            return Result.Failure<List<AuditLogDto>>(Error.Validation(ErrorCodes.Auth.ACCESS_DENIED));
        }

        var retentionDays = await _entitlementService.GetAuditRetentionDaysAsync(cancellationToken);
        if (retentionDays == 0)
        {
            return Result.Failure<List<AuditLogDto>>(Error.Forbidden(ErrorCodes.Saas.SUBSCRIPTION_EXPIRED));
        }

        DateTime? effectiveFromUtc = request.FromDate?.ToUniversalTime();

        if (retentionDays > 0)
        {
            var minAllowedUtc = DateTime.UtcNow.AddDays(-retentionDays);
            if (!effectiveFromUtc.HasValue || effectiveFromUtc.Value < minAllowedUtc)
            {
                effectiveFromUtc = minAllowedUtc;
            }
        }

        var query = _dbContext.AuditLogs.AsNoTracking();

        if (!_tenantContext.IsSuperAdmin)
        {
            var systemAdminIds = _dbContext.SystemAdmins.Select(sa => sa.UserId);
            query = query.Where(x => x.TenantId == _tenantContext.TenantId && !systemAdminIds.Contains(x.UserId));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(x => x.UserEmail.ToLower().Contains(term) ||
                                     x.Details.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(request.EntityName))
        {
            query = query.Where(x => x.EntityName == request.EntityName);
        }

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            query = query.Where(x => x.Action == request.Action);
        }

        if (request.UserId.HasValue && request.UserId.Value != Guid.Empty)
        {
            query = query.Where(x => x.UserId == request.UserId.Value);
        }

        if (effectiveFromUtc.HasValue)
        {
            query = query.Where(x => x.CreatedAtUtc >= effectiveFromUtc.Value);
        }

        if (request.ToDate.HasValue)
        {
            var endOfDay = request.ToDate.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(x => x.CreatedAtUtc <= endOfDay.ToUniversalTime());
        }

        var logs = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(500)
            .Select(x => new AuditLogDto(
                x.Id,
                x.UserId,
                x.UserEmail,
                x.Action,
                x.Details,
                x.CreatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        return Result<List<AuditLogDto>>.Success(logs);
    }
}