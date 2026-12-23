using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetMeatBatchReadings;

public sealed class GetMeatBatchReadingsHandler : IRequestHandler<GetMeatBatchReadingsQuery, Result<List<MeatReadingDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetMeatBatchReadingsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<MeatReadingDto>>> Handle(GetMeatBatchReadingsQuery request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.MeatBatches
            .AsNoTracking()
            .Include(b => b.Readings)
            .FirstOrDefaultAsync(b => b.Id == request.MeatBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<List<MeatReadingDto>>(Error.NotFound(ErrorCodes.MeatProcessing.BATCH_NOT_FOUND));

        var result = batch.Readings
            .OrderByDescending(r => r.RecordedAt)
            .Select(r => new MeatReadingDto(
                r.Id,
                r.RecordedAt,
                r.CurrentWeightKg,
                r.Temperature,
                r.HumidityPercentage,
                r.TurnedOrSmoked,
                r.SensoryNotes))
            .ToList();

        return Result.Success(result);
    }
}