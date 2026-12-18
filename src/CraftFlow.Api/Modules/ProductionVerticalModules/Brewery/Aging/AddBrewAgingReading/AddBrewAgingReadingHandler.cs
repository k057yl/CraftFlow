using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.AddBrewAgingReading;

public sealed class AddBrewAgingReadingHandler : IRequestHandler<AddBrewAgingReadingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;

    public AddBrewAgingReadingHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<Guid>> Handle(
        AddBrewAgingReadingCommand command,
        CancellationToken cancellationToken)
    {
        var lot = await _dbContext.BrewAgingLots
            .Include(l => l.Readings)
            .FirstOrDefaultAsync(l => l.Id == command.BrewAgingLotId, cancellationToken);

        if (lot is null)
            return Result.Failure<Guid>(ErrorCodes.Brewery.AGING_LOT_NOT_FOUND);

        try
        {
            var req = command.Request;
            var reading = lot.AddReading(
                req.Temperature,
                req.GravityPlato,
                req.Ph,
                req.PressureBar,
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