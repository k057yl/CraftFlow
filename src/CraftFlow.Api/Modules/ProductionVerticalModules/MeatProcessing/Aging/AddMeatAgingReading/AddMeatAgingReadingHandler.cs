using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.AddMeatAgingReading;

public sealed class AddMeatAgingReadingHandler : IRequestHandler<AddMeatAgingReadingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;

    public AddMeatAgingReadingHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<Guid>> Handle(
        AddMeatAgingReadingCommand command,
        CancellationToken cancellationToken)
    {
        var lot = await _dbContext.MeatAgingLots
            .Include(l => l.Readings)
            .FirstOrDefaultAsync(l => l.Id == command.MeatAgingLotId, cancellationToken);

        if (lot is null)
            return Result.Failure<Guid>(ErrorCodes.MeatProcessing.AGING_LOT_NOT_FOUND);

        try
        {
            var req = command.Request;
            var reading = lot.AddReading(
                req.Temperature,
                req.HumidityPercentage,
                req.SampleWeightKg,
                req.Turned,
                req.Smoked,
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