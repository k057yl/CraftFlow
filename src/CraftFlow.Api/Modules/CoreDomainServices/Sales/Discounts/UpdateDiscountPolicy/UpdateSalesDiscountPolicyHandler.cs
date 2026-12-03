using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Discounts.UpdateDiscountPolicy;
public sealed class UpdateSalesDiscountPolicyHandler : IRequestHandler<UpdateSalesDiscountPolicyCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public UpdateSalesDiscountPolicyHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> Handle(UpdateSalesDiscountPolicyCommand request, CancellationToken cancellationToken)
    {
        var org = await _dbContext.Organizations
            .FirstOrDefaultAsync(o => o.Id == _tenantContext.TenantId, cancellationToken);

        if (org is null)
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        var policy = new SalesDiscountPolicy
        {
            StackingMode = request.StackingMode,
            MaxTotalDiscountPercentage = request.MaxTotalDiscountPercentage,
            CumulativeTiers = request.CumulativeTiers
                .OrderBy(t => t.MinTotalSpent)
                .ToList()
        };

        org.UpdateDiscountPolicy(policy);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(true);
    }
}