using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.DiscardBrewAgingLot;

public sealed class DiscardBrewAgingLotHandler : IRequestHandler<DiscardBrewAgingLotCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public DiscardBrewAgingLotHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        DiscardBrewAgingLotCommand command,
        CancellationToken cancellationToken)
    {
        var lot = await _dbContext.BrewAgingLots
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Id == command.BrewAgingLotId, cancellationToken);

        if (lot is null)
            return Result.Failure(ErrorCodes.Brewery.AGING_LOT_NOT_FOUND);

        if (string.IsNullOrWhiteSpace(command.Request.Reason))
            return Result.Failure(ErrorCodes.General.VALUE_REQUIRED);

        try
        {
            var reason = command.Request.Reason.Trim();

            if (command.Request.ItemIds is { Count: > 0 })
                lot.DiscardSpecificItems(command.Request.ItemIds, reason);
            else
                lot.Discard();

            if (lot.State == BrewAgingState.DISCARDED)
            {
                var batch = await _dbContext.BrewBatches
                    .FirstOrDefaultAsync(b => b.Id == lot.ProductionBatchId, cancellationToken);

                batch?.Discard(reason);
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