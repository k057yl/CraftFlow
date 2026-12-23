using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.DiscardMeatAgingItems;

public sealed class DiscardMeatAgingItemsHandler : IRequestHandler<DiscardMeatAgingItemsCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public DiscardMeatAgingItemsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        DiscardMeatAgingItemsCommand command,
        CancellationToken cancellationToken)
    {
        var lot = await _dbContext.MeatAgingLots
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Id == command.LotId, cancellationToken);

        if (lot is null)
            return Result.Failure(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        try
        {
            lot.DiscardSpecificItems(command.Request.ItemIds, command.Request.Reason.Trim());
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}