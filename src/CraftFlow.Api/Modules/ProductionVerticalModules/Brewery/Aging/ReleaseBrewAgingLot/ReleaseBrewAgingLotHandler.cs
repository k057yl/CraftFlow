using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.ReleaseBrewAgingLot;

public sealed class ReleaseBrewAgingLotHandler : IRequestHandler<ReleaseBrewAgingLotCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public ReleaseBrewAgingLotHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        ReleaseBrewAgingLotCommand command,
        CancellationToken cancellationToken)
    {
        var lot = await _dbContext.BrewAgingLots
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Id == command.BrewAgingLotId, cancellationToken);

        if (lot is null)
            return Result.Failure(ErrorCodes.Brewery.AGING_LOT_NOT_FOUND);

        try
        {
            if (command.Request.FinalVolumes is { Count: > 0 })
                lot.UpdateUnitVolumes(command.Request.FinalVolumes);

            lot.Release();

            var batch = await _dbContext.BrewBatches
                .FirstOrDefaultAsync(b => b.Id == lot.ProductionBatchId, cancellationToken);

            if (batch is not null)
            {
                var releasedItems = lot.Items
                    .Where(i => i.State == BrewAgingItemState.RELEASED)
                    .ToList();

                var finalVolume = releasedItems.Sum(i => i.CurrentVolume);

                batch.Complete(
                    finalVolume > 0 ? finalVolume : lot.InitialQuantity,
                    releasedItems.Count,
                    batch.OverheadPercentage,
                    batch.BatchNumber);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            return Result.Failure(ex.Message);
        }
    }
}