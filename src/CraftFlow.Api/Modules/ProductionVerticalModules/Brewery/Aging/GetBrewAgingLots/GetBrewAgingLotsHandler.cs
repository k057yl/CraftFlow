using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.GetBrewAgingLots;

public sealed class GetBrewAgingLotsHandler : IRequestHandler<GetBrewAgingLotsQuery, Result<IReadOnlyList<BrewAgingLotDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetBrewAgingLotsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<IReadOnlyList<BrewAgingLotDto>>> Handle(
        GetBrewAgingLotsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.BrewAgingLots
            .AsNoTracking()
            .Include(l => l.Items)
            .Include(l => l.Readings)
            .AsQueryable();

        if (!request.IncludeClosed)
        {
            query = query.Where(l =>
                l.State != BrewAgingState.RELEASED &&
                l.State != BrewAgingState.DISCARDED);
        }

        var lots = await query
            .OrderByDescending(l => l.PlacedAt)
            .ToListAsync(cancellationToken);

        var result = lots.Select(l => new BrewAgingLotDto(
            l.Id,
            l.ProductionBatchId,
            l.ProductId,
            l.AgingChamberId,
            l.StorageLocationId,
            l.BatchNumber,
            l.UnitsCount,
            l.InitialQuantity,
            l.CurrentQuantity,
            l.State,
            l.PlacedAt,
            l.TargetReleaseDate,
            l.ActualReleaseDate,
            l.Items.Select(i => new BrewAgingLotItemDto(
                i.Id,
                i.ItemNumber,
                i.InitialVolume,
                i.CurrentVolume,
                i.State,
                i.DiscardReason)).ToList(),
            l.Readings
                .OrderByDescending(r => r.RecordedAt)
                .Select(r => new BrewAgingReadingDto(
                    r.Id,
                    r.RecordedAt,
                    r.Temperature,
                    r.GravityPlato,
                    r.Ph,
                    r.PressureBar,
                    r.SensoryNotes)).ToList()))
            .ToList();

        return Result.Success<IReadOnlyList<BrewAgingLotDto>>(result);
    }
}