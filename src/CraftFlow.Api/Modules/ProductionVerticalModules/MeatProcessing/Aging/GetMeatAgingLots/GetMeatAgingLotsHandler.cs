using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.GetMeatAgingLots;

public sealed class GetMeatAgingLotsHandler : IRequestHandler<GetMeatAgingLotsQuery, Result<IReadOnlyList<MeatAgingLotDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetMeatAgingLotsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<IReadOnlyList<MeatAgingLotDto>>> Handle(
        GetMeatAgingLotsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.MeatAgingLots
            .AsNoTracking()
            .Include(l => l.Items)
            .Include(l => l.Readings)
            .AsQueryable();

        if (!request.IncludeClosed)
        {
            query = query.Where(l =>
                l.State != MeatAgingState.RELEASED &&
                l.State != MeatAgingState.DISCARDED);
        }

        var lots = await query
            .OrderByDescending(l => l.PlacedAt)
            .ToListAsync(cancellationToken);

        var result = lots.Select(l => new MeatAgingLotDto(
            l.Id,
            l.ProductionBatchId,
            l.ProductId,
            l.MeatAgingChamberId,
            l.StorageLocationId,
            l.BatchNumber,
            l.UnitsCount,
            l.InitialQuantityKg,
            l.CurrentQuantityKg,
            l.ShrinkagePercentage,
            l.State,
            l.PlacedAt,
            l.TargetReleaseDate,
            l.ActualReleaseDate,
            l.Items.Select(i => new MeatAgingLotItemDto(
                i.Id,
                i.ItemNumber,
                i.InitialWeightKg,
                i.CurrentWeightKg,
                i.State,
                i.DiscardReason)).ToList(),
            l.Readings
                .OrderByDescending(r => r.RecordedAt)
                .Select(r => new MeatAgingReadingDto(
                    r.Id,
                    r.RecordedAt,
                    r.Temperature,
                    r.HumidityPercentage,
                    r.SampleWeightKg,
                    r.Turned,
                    r.Smoked,
                    r.SensoryNotes)).ToList()))
            .ToList();

        return Result.Success<IReadOnlyList<MeatAgingLotDto>>(result);
    }
}