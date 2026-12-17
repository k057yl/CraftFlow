using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.CompleteMeatBatch;

public sealed class CompleteMeatBatchHandler : IRequestHandler<CompleteMeatBatchCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public CompleteMeatBatchHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(CompleteMeatBatchCommand command, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.MeatBatches
            .FirstOrDefaultAsync(b => b.Id == command.BatchId, cancellationToken);

        if (batch is null)
            return Result.Failure(ErrorCodes.MeatProcessing.BATCH_NOT_FOUND);

        if (command.Request.ActualOutputQuantity <= 0)
            return Result.Failure(ErrorCodes.General.INVALID_AMOUNT);

        try
        {
            batch.Complete(
                command.Request.ActualOutputQuantity,
                command.Request.UnitsCount,
                command.Request.OverheadPercentage,
                command.Request.BatchNumber?.Trim());

            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}