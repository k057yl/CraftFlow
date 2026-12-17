using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.MoveBrewToConditioning;

public sealed class MoveBrewToConditioningHandler : IRequestHandler<MoveBrewToConditioningCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public MoveBrewToConditioningHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(MoveBrewToConditioningCommand request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.BrewBatches
            .FirstOrDefaultAsync(b => b.Id == request.BrewBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure(Error.NotFound(ErrorCodes.Brewery.BATCH_NOT_FOUND));

        batch.MoveToConditioning();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}