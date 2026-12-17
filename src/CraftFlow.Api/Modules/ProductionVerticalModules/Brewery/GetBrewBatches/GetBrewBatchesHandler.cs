using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.GetBrewBatches;

public sealed class GetBrewBatchesHandler : IRequestHandler<GetBrewBatchesQuery, Result<List<BrewBatchDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetBrewBatchesHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<BrewBatchDto>>> Handle(GetBrewBatchesQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.BrewBatches
            .AsNoTracking()
            .Include(b => b.Readings)
            .AsQueryable();

        if (!request.IncludeCompleted)
        {
            query = query.Where(b => b.Stage == BrewStage.BREWING_AND_PRIMARY || b.Stage == BrewStage.CONDITIONING_COLD);
        }

        var now = DateTime.UtcNow;
        var batches = await query
            .OrderByDescending(b => b.StartedAt)
            .ToListAsync(cancellationToken);

        var result = batches.Select(b => new BrewBatchDto(
            b.Id,
            b.BatchNumber,
            b.RecipeName,
            b.PlannedVolumeLiters,
            b.OriginalGravityPlato,
            b.CurrentGravityPlato,
            b.CalculatedAbv,
            b.CurrentPh,
            b.TargetTemperature,
            b.FermenterInfo,
            b.Stage,
            b.StartedAt,
            b.MovedToConditioningAt,
            b.CompletedAt,
            (int)Math.Max(0, (now - b.StartedAt).TotalDays),
            b.Readings
                .OrderByDescending(r => r.RecordedAt)
                .Select(r => new BrewReadingDto(
                    r.Id,
                    r.RecordedAt,
                    r.GravityPlato,
                    r.Ph,
                    r.Temperature,
                    r.PressureBar,
                    r.DryHoppedOrTransferred,
                    r.SensoryNotes))
                .ToList()
        )).ToList();

        return Result.Success(result);
    }
}