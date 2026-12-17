using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.GetMeatAgingChambers;

public sealed class GetMeatAgingChambersHandler : IRequestHandler<GetMeatAgingChambersQuery, Result<IReadOnlyList<MeatAgingChamberDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetMeatAgingChambersHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<IReadOnlyList<MeatAgingChamberDto>>> Handle(
        GetMeatAgingChambersQuery request,
        CancellationToken cancellationToken)
    {
        var chambers = await _dbContext.MeatAgingChambers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new MeatAgingChamberDto(
                c.Id,
                c.Name,
                c.TargetTemperature,
                c.TargetHumidity))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<MeatAgingChamberDto>>(chambers);
    }
}