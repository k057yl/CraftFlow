using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetMeatBatches;

public sealed class GetMeatBatchesHandler : IRequestHandler<GetMeatBatchesQuery, Result<IReadOnlyList<MeatBatchDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetMeatBatchesHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<IReadOnlyList<MeatBatchDto>>> Handle(
        GetMeatBatchesQuery request,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.MeatBatches
            .AsNoTracking()
            .Include(b => b.Readings)
            .AsQueryable();

        if (!request.IncludeClosed)
        {
            query = query.Where(b =>
                b.Stage != MeatBatchStage.COMPLETED &&
                b.Stage != MeatBatchStage.DISCARDED);
        }

        var batches = await query
            .OrderByDescending(b => b.StartedAt)
            .Select(b => new MeatBatchDto(
                b.Id,
                b.RecipeId,
                b.TargetProductId,
                b.WarehouseId,
                b.DestinationWarehouseId,
                b.EquipmentLocationId,
                b.ResponsibleUserId,
                b.BatchNumber,
                b.RecipeName,
                b.RawMeatWeightKg,
                b.CurrentWeightKg,
                b.ShrinkagePercentage,
                b.ChamberOrHookInfo,
                b.ActualOutputQuantity,
                b.UnitsCount,
                b.OverheadPercentage,
                b.DiscardReason,
                b.Stage,
                b.TargetDurationMinutes,
                b.StartedAt,
                b.StageChangedAt,
                b.CompletedAt,
                b.DiscardedAt,
                b.Readings
                    .OrderByDescending(r => r.RecordedAt)
                    .Select(r => new MeatReadingDto(
                        r.Id,
                        r.RecordedAt,
                        r.CurrentWeightKg,
                        r.Temperature,
                        r.HumidityPercentage,
                        r.TurnedOrSmoked,
                        r.SensoryNotes))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<MeatBatchDto>>(batches);
    }
}