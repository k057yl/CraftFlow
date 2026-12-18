using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.DiscardMeatAgingLot;

public sealed class DiscardMeatAgingLotHandler : IRequestHandler<DiscardMeatAgingLotCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public DiscardMeatAgingLotHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        DiscardMeatAgingLotCommand command,
        CancellationToken cancellationToken)
    {
        var lot = await _dbContext.MeatAgingLots
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Id == command.MeatAgingLotId, cancellationToken);

        if (lot is null)
            return Result.Failure(ErrorCodes.MeatProcessing.AGING_LOT_NOT_FOUND);

        if (string.IsNullOrWhiteSpace(command.Request.Reason))
            return Result.Failure(ErrorCodes.General.VALUE_REQUIRED);

        try
        {
            if (command.Request.ItemIds is { Count: > 0 })
                lot.DiscardSpecificItems(command.Request.ItemIds, command.Request.Reason.Trim());
            else
                lot.Discard();

            if (lot.State == MeatAgingState.DISCARDED)
            {
                var batch = await _dbContext.MeatBatches
                    .FirstOrDefaultAsync(b => b.Id == lot.ProductionBatchId, cancellationToken);

                batch?.Discard(command.Request.Reason.Trim());
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}