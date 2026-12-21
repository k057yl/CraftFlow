using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.AddCheeseReading;

public sealed class AddCheeseReadingHandler : IRequestHandler<AddCheeseReadingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;

    public AddCheeseReadingHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<Guid>> Handle(AddCheeseReadingCommand request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.CheeseBatches
            .Include(b => b.Readings)
            .FirstOrDefaultAsync(b => b.Id == request.CheeseBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        var reading = batch.AddReading(
            request.Temperature,
            request.Ph,
            request.AcidityTurner,
            request.RennetAddedOrCurdCut,
            request.SensoryNotes);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(reading.Id);
    }
}