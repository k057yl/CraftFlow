using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.DiscardMeatBatch;

public sealed class DiscardMeatBatchHandler : IRequestHandler<DiscardMeatBatchCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public DiscardMeatBatchHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(DiscardMeatBatchCommand command, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.MeatBatches
            .FirstOrDefaultAsync(b => b.Id == command.BatchId, cancellationToken);

        if (batch is null)
            return Result.Failure(ErrorCodes.MeatProcessing.BATCH_NOT_FOUND);

        if (string.IsNullOrWhiteSpace(command.Request.Reason))
            return Result.Failure(ErrorCodes.General.VALUE_REQUIRED);

        try
        {
            batch.Discard(command.Request.Reason.Trim());
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}