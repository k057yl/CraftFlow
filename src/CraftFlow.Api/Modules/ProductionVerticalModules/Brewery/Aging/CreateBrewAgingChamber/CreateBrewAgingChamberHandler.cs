using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.CreateBrewAgingChamber;

public sealed class CreateBrewAgingChamberHandler : IRequestHandler<CreateBrewAgingChamberCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CreateBrewAgingChamberHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(
        CreateBrewAgingChamberCommand command,
        CancellationToken cancellationToken)
    {
        var req = command.Request;
        if (string.IsNullOrWhiteSpace(req.Name))
            return Result.Failure<Guid>(ErrorCodes.Brewery.AGING_CHAMBER_NAME_REQUIRED);

        try
        {
            var chamber = BrewAgingChamber.Create(
                _tenantContext.TenantId,
                req.Name,
                req.TargetTemperature,
                req.MaxCapacityLiters);

            _dbContext.BrewAgingChambers.Add(chamber);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success(chamber.Id);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<Guid>(ex.Message);
        }
    }
}