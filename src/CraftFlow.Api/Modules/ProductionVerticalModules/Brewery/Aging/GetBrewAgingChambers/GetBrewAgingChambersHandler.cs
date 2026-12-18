using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.GetBrewAgingChambers;

public sealed class GetBrewAgingChambersHandler : IRequestHandler<GetBrewAgingChambersQuery, Result<IReadOnlyList<BrewAgingChamberDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetBrewAgingChambersHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<IReadOnlyList<BrewAgingChamberDto>>> Handle(
        GetBrewAgingChambersQuery request,
        CancellationToken cancellationToken)
    {
        var chambers = await _dbContext.BrewAgingChambers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new BrewAgingChamberDto(
                c.Id,
                c.Name,
                c.TargetTemperature,
                c.MaxCapacityLiters))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<BrewAgingChamberDto>>(chambers);
    }
}