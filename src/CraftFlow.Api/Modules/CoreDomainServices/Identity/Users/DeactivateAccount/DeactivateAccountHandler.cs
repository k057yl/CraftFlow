using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Users.DeactivateAccount;

public class DeactivateAccountHandler : IRequestHandler<DeactivateAccountCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public DeactivateAccountHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> Handle(DeactivateAccountCommand request, CancellationToken cancellationToken)
    {
        if (_tenantContext.IsSuperAdmin)
        {
            return Result.Failure<bool>(Error.Forbidden("SUPER_ADMIN_ACCOUNT_CANNOT_BE_DEACTIVATED"));
        }

        var userId = _tenantContext.UserId;
        var tenantId = _tenantContext.TenantId;

        var isSystemAdmin = await _dbContext.SystemAdmins
            .AsNoTracking()
            .AnyAsync(sa => sa.UserId == userId, cancellationToken);

        if (isSystemAdmin)
        {
            return Result.Failure<bool>(Error.Forbidden("SUPER_ADMIN_ACCOUNT_CANNOT_BE_DEACTIVATED"));
        }

        if (_tenantContext.Role != TenantRole.OWNER)
        {
            return Result.Failure<bool>(Error.Forbidden("ONLY_OWNER_CAN_DEACTIVATE_ACCOUNT"));
        }

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null || !string.Equals(user.Email.Trim(), request.ConfirmationEmail?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure<bool>(Error.Validation("CONFIRMATION_EMAIL_MISMATCH"));
        }

        var org = await _dbContext.Organizations
            .IgnoreQueryFilters()
            .Include(o => o.Members)
            .FirstOrDefaultAsync(o => o.Id == tenantId, cancellationToken);

        if (org != null)
        {
            var memberUserIds = org.Members.Select(m => m.UserId).ToList();

            var containsSystemAdmin = await _dbContext.SystemAdmins
                .AsNoTracking()
                .AnyAsync(sa => memberUserIds.Contains(sa.UserId), cancellationToken);

            if (containsSystemAdmin)
            {
                return Result.Failure<bool>(Error.Forbidden("SUPER_ADMIN_TENANT_CANNOT_BE_DEACTIVATED"));
            }

            org.DeactivateByOwner();

            var usersToDeactivate = await _dbContext.Users
                .IgnoreQueryFilters()
                .Where(u => memberUserIds.Contains(u.Id))
                .ToListAsync(cancellationToken);

            foreach (var u in usersToDeactivate)
            {
                u.Deactivate();
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(true);
    }
}