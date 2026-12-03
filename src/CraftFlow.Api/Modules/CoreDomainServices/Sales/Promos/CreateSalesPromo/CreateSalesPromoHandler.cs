using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Promos.CreateSalesPromo;
public sealed class CreateSalesPromoHandler : IRequestHandler<CreateSalesPromoCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CreateSalesPromoHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(CreateSalesPromoCommand request, CancellationToken cancellationToken)
    {
        var promo = SalesPromo.Create(
            _tenantContext.TenantId,
            request.Name,
            request.DiscountPercentage,
            request.StartsAtUtc,
            request.EndsAtUtc,
            request.ProductId);

        _dbContext.SalesPromos.Add(promo);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(promo.Id);
    }
}