using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.GetBrewBatchReadings;

public sealed class GetBrewBatchReadingsHandler : IRequestHandler<GetBrewBatchReadingsQuery, Result<List<BrewReadingDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetBrewBatchReadingsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<BrewReadingDto>>> Handle(GetBrewBatchReadingsQuery request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.BrewBatches
            .AsNoTracking()
            .Include(b => b.Readings)
            .FirstOrDefaultAsync(b => b.Id == request.BrewBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<List<BrewReadingDto>>(Error.NotFound(ErrorCodes.Brewery.BATCH_NOT_FOUND));

        var result = batch.Readings
            .OrderByDescending(r => r.RecordedAt)
            .Select(r => new BrewReadingDto(
                r.Id,
                r.RecordedAt,
                r.GravityPlato,
                r.Ph,
                r.Temperature,
                r.PressureBar,
                r.DryHoppedOrTransferred,
                r.SensoryNotes))
            .ToList();

        return Result.Success(result);
    }
}