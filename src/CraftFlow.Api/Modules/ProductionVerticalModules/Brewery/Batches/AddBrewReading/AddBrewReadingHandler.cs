using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.AddBrewReading;

public sealed class AddBrewReadingHandler : IRequestHandler<AddBrewReadingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;

    public AddBrewReadingHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<Guid>> Handle(AddBrewReadingCommand request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.BrewBatches
            .Include(b => b.Readings)
            .FirstOrDefaultAsync(b => b.Id == request.BrewBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Brewery.BATCH_NOT_FOUND));

        var reading = batch.AddReading(
            request.GravityPlato,
            request.Ph,
            request.Temperature,
            request.PressureBar,
            request.DryHoppedOrTransferred,
            request.SensoryNotes
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(reading.Id);
    }
}