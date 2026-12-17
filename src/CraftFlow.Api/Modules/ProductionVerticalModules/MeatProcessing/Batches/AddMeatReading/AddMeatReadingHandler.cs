using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.AddMeatReading;

public sealed class AddMeatReadingHandler : IRequestHandler<AddMeatReadingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;

    public AddMeatReadingHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<Guid>> Handle(AddMeatReadingCommand command, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.MeatBatches
            .Include(b => b.Readings)
            .FirstOrDefaultAsync(b => b.Id == command.BatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<Guid>(ErrorCodes.MeatProcessing.BATCH_NOT_FOUND);

        try
        {
            var req = command.Request;
            var reading = batch.AddReading(
                req.CurrentWeightKg,
                req.Temperature,
                req.HumidityPercentage,
                req.TurnedOrSmoked,
                req.SensoryNotes?.Trim());

            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success(reading.Id);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<Guid>(ex.Message);
        }
    }
}