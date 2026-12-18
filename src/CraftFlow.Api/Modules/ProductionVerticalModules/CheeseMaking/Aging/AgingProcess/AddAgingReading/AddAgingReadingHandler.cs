using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.AddAgingReading;

public sealed class AddAgingReadingHandler : IRequestHandler<AddAgingReadingCommand, Result<AgingReadingDto>>
{
    private readonly AppDbContext _dbContext;

    public AddAgingReadingHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<AgingReadingDto>> Handle(AddAgingReadingCommand request, CancellationToken cancellationToken)
    {
        var lot = await _dbContext.CheeseAgingLots
            .FirstOrDefaultAsync(l => l.Id == request.AgingLotId, cancellationToken);

        if (lot is null)
        {
            return Result.Failure<AgingReadingDto>(ErrorCodes.General.NOT_FOUND);
        }

        try
        {
            var reading = lot.AddReading(
                request.Temperature,
                request.HumidityPercentage,
                request.SampleWeightKg,
                request.Flipped,
                request.WashedOrBrushed,
                request.SensoryNotes);

            _dbContext.CheeseAgingReadings.Add(reading);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success(new AgingReadingDto(
                reading.Id,
                reading.RecordedAt,
                reading.Temperature,
                reading.HumidityPercentage,
                reading.SampleWeightKg,
                reading.Flipped,
                reading.WashedOrBrushed,
                reading.SensoryNotes));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<AgingReadingDto>(ex.Message);
        }
    }
}