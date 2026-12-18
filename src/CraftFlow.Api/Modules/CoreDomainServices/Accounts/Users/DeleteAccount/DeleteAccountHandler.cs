using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.DeleteAccount;

public class DeleteAccountHandler : IRequestHandler<DeleteAccountCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public DeleteAccountHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> Handle(DeleteAccountCommand request, CancellationToken cancellationToken)
    {
        if (_tenantContext.IsSuperAdmin)
        {
            return Result.Failure<bool>(Error.Forbidden("SUPER_ADMIN_ACCOUNT_CANNOT_BE_DELETED"));
        }

        var userId = _tenantContext.UserId;
        var tenantId = _tenantContext.TenantId;

        var isSystemAdmin = await _dbContext.SystemAdmins
            .AsNoTracking()
            .AnyAsync(sa => sa.UserId == userId, cancellationToken);

        if (isSystemAdmin)
        {
            return Result.Failure<bool>(Error.Forbidden("SUPER_ADMIN_ACCOUNT_CANNOT_BE_DELETED"));
        }

        if (_tenantContext.Role != TenantRole.OWNER)
        {
            return Result.Failure<bool>(Error.Validation("ONLY_OWNER_CAN_DELETE_ACCOUNT"));
        }

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null || !string.Equals(user.Email.Trim(), request.ConfirmationEmail?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure<bool>(Error.Validation("CONFIRMATION_EMAIL_MATCH"));
        }

        await HardDeleteTenantDataAsync(tenantId, _dbContext, cancellationToken);

        return Result.Success(true);
    }

    public static async Task HardDeleteTenantDataAsync(Guid tenantId, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var tenantUserIds = await dbContext.OrganizationMembers
            .IgnoreQueryFilters()
            .Where(m => m.TenantId == tenantId)
            .Select(m => m.UserId)
            .ToListAsync(cancellationToken);

        var systemAdminUserIds = await dbContext.SystemAdmins
            .Select(sa => sa.UserId)
            .ToListAsync(cancellationToken);

        if (tenantUserIds.Intersect(systemAdminUserIds).Any())
        {
            throw new InvalidOperationException("SUPER_ADMIN_TENANT_CANNOT_BE_DELETED");
        }

        await dbContext.AuditLogs.IgnoreQueryFilters().Where(a => a.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.SubscriptionPayments.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.TenantSubscriptions.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await dbContext.StockLots.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.CheeseAgingLotItems.IgnoreQueryFilters()
            .Where(i => dbContext.CheeseAgingLots.IgnoreQueryFilters().Any(l => l.Id == i.AgingLotId && l.TenantId == tenantId))
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.CheeseAgingLots.IgnoreQueryFilters().Where(a => a.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.CheeseAgingChambers.IgnoreQueryFilters().Where(a => a.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await dbContext.CheeseBatches.IgnoreQueryFilters().Where(b => b.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.PurchaseOrderItems.IgnoreQueryFilters()
            .Where(i => dbContext.PurchaseOrders.IgnoreQueryFilters().Any(o => o.Id == i.PurchaseOrderId && o.TenantId == tenantId))
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.PurchaseOrders.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.SalesOrders.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await dbContext.Recipes.IgnoreQueryFilters().Where(r => r.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Products.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.RawMaterials.IgnoreQueryFilters().Where(r => r.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Warehouses.IgnoreQueryFilters().Where(w => w.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Suppliers.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Customers.IgnoreQueryFilters().Where(c => c.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await dbContext.OrganizationMembers.IgnoreQueryFilters().Where(m => m.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Organizations.IgnoreQueryFilters().Where(o => o.Id == tenantId).ExecuteDeleteAsync(cancellationToken);

        if (tenantUserIds.Count > 0)
        {
            var userIdsToDelete = tenantUserIds.Except(systemAdminUserIds).ToList();

            if (userIdsToDelete.Count > 0)
            {
                await dbContext.Users
                    .IgnoreQueryFilters()
                    .Where(u => userIdsToDelete.Contains(u.Id))
                    .ExecuteDeleteAsync(cancellationToken);
            }
        }
    }
}