using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Discounts.GetDiscountPolicy;
public sealed class GetSalesDiscountPolicyHandler : IRequestHandler<GetSalesDiscountPolicyQuery, Result<SalesDiscountPolicy>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public GetSalesDiscountPolicyHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<SalesDiscountPolicy>> Handle(GetSalesDiscountPolicyQuery request, CancellationToken cancellationToken)
    {
        var org = await _dbContext.Organizations
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == _tenantContext.TenantId, cancellationToken);

        if (org is null)
            return Result.Failure<SalesDiscountPolicy>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        return Result.Success(org.GetDiscountPolicy());
    }
}