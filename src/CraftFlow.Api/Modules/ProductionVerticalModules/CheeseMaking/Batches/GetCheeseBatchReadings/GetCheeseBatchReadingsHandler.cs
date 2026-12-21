using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.GetCheeseBatchReadings;

public sealed class GetCheeseBatchReadingsHandler : IRequestHandler<GetCheeseBatchReadingsQuery, Result<List<CheeseReadingDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetCheeseBatchReadingsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<CheeseReadingDto>>> Handle(GetCheeseBatchReadingsQuery request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.CheeseBatches
            .AsNoTracking()
            .Include(b => b.Readings)
            .FirstOrDefaultAsync(b => b.Id == request.CheeseBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<List<CheeseReadingDto>>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

        var result = batch.Readings
            .OrderByDescending(r => r.RecordedAt)
            .Select(r => new CheeseReadingDto(
                r.Id,
                r.RecordedAt,
                r.Temperature,
                r.Ph,
                r.AcidityTurner,
                r.RennetAddedOrCurdCut,
                r.SensoryNotes))
            .ToList();

        return Result.Success(result);
    }
}