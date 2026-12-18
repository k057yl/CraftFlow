using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using static CraftFlow.Api.Core.Constants.SecurityConstants;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Chambers.CreateChamber;

public class CreateChamberHandler : IRequestHandler<CreateChamberCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IMemoryCache _cache;

    public CreateChamberHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        IMemoryCache cache)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _cache = cache;
    }

    public async Task<Result<Guid>> Handle(CreateChamberCommand request, CancellationToken cancellationToken)
    {
        var chamber = CheeseAgingChamber.Create(
            _tenantContext.TenantId,
            request.Name,
            request.TargetTemperature,
            request.TargetHumidity
        );

        _dbContext.CheeseAgingChambers.Add(chamber);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _cache.Remove(CacheKeys.QuotaCount<CheeseAgingChamber>(_tenantContext.TenantId));

        return Result.Success(chamber.Id);
    }
}