using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.ReleaseMeatAgingLot;

public sealed class ReleaseMeatAgingLotHandler : IRequestHandler<ReleaseMeatAgingLotCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public ReleaseMeatAgingLotHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        ReleaseMeatAgingLotCommand command,
        CancellationToken cancellationToken)
    {
        var lot = await _dbContext.MeatAgingLots
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Id == command.MeatAgingLotId, cancellationToken);

        if (lot is null)
            return Result.Failure(ErrorCodes.CheeseMaking.AGING_LOT_NOT_FOUND);

        try
        {
            if (command.Request.FinalWeights is { Count: > 0 })
                lot.UpdateItemWeights(command.Request.FinalWeights);

            lot.Release();

            var batch = await _dbContext.MeatBatches
                .FirstOrDefaultAsync(b => b.Id == lot.ProductionBatchId, cancellationToken);

            if (batch is not null)
            {
                var finalWeight = lot.Items
                    .Where(i => i.State == SharedKernel.Enums.MeatProcessing.MeatAgingItemState.RELEASED)
                    .Sum(i => i.CurrentWeightKg);

                batch.Complete(
                    finalWeight > 0 ? finalWeight : lot.InitialQuantityKg,
                    lot.Items.Count(i => i.State == SharedKernel.Enums.MeatProcessing.MeatAgingItemState.RELEASED),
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