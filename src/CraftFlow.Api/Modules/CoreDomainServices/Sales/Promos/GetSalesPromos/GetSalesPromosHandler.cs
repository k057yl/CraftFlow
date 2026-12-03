using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Promos.GetSalesPromos;
public sealed class GetSalesPromosHandler : IRequestHandler<GetSalesPromosQuery, Result<List<SalesPromoDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetSalesPromosHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<SalesPromoDto>>> Handle(GetSalesPromosQuery request, CancellationToken cancellationToken)
    {
        var promos = await _dbContext.SalesPromos
            .AsNoTracking()
            .OrderByDescending(p => p.StartsAtUtc)
            .Select(p => new SalesPromoDto(
                p.Id,
                p.Name,
                p.DiscountPercentage,
                p.ProductId,
                p.ProductId.HasValue
                    ? _dbContext.Products.Where(prod => prod.Id == p.ProductId.Value).Select(prod => prod.Name).FirstOrDefault()
                    : null,
                p.StartsAtUtc,
                p.EndsAtUtc,
                p.IsActive))
            .ToListAsync(cancellationToken);

        return Result.Success(promos);
    }
}