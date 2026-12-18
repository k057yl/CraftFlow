using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.DiscardBrewBatch;

public sealed class DiscardBrewBatchHandler : IRequestHandler<DiscardBrewBatchCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public DiscardBrewBatchHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(DiscardBrewBatchCommand request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.BrewBatches
            .FirstOrDefaultAsync(b => b.Id == request.BrewBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure(Error.NotFound(ErrorCodes.Brewery.BATCH_NOT_FOUND));

        batch.Discard(request.Reason);

        if (batch.EquipmentLocationId != Guid.Empty)
        {
            var equipmentLocation = await _dbContext.StorageLocations
                .FirstOrDefaultAsync(l => l.Id == batch.EquipmentLocationId, cancellationToken);

            equipmentLocation?.ReleaseFromDiscard();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}