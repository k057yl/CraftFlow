using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.Events;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.CompleteBrewBatch;

public sealed class CompleteBrewBatchHandler : IRequestHandler<CompleteBrewBatchCommand, Result>
{
    private readonly AppDbContext _dbContext;
    private readonly IPublisher _publisher;

    public CompleteBrewBatchHandler(AppDbContext dbContext, IPublisher publisher)
    {
        _dbContext = dbContext;
        _publisher = publisher;
    }

    public async Task<Result> Handle(CompleteBrewBatchCommand request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.BrewBatches
            .FirstOrDefaultAsync(b => b.Id == request.BrewBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure(Error.NotFound(ErrorCodes.Brewery.BATCH_NOT_FOUND));

        var validVolumes = request.ItemWeights?.Where(w => w > 0).ToList();
        decimal totalOutput = (validVolumes != null && validVolumes.Count > 0)
            ? validVolumes.Sum()
            : request.ActualOutputQuantity;

        int finalUnitsCount = (validVolumes != null && validVolumes.Count > 0)
            ? validVolumes.Count
            : Math.Max(1, request.UnitsCount);

        if (totalOutput <= 0)
            return Result.Failure(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));

        if (request.RequiresAging && (!request.AgingChamberId.HasValue || request.AgingChamberId.Value == Guid.Empty))
            return Result.Failure(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));

        if (batch.EquipmentLocationId != Guid.Empty)
        {
            var equipmentLocation = await _dbContext.StorageLocations
                .FirstOrDefaultAsync(l => l.Id == batch.EquipmentLocationId, cancellationToken);

            equipmentLocation?.ReleaseFromProduction();
        }

        var finalBatchNumber = !string.IsNullOrWhiteSpace(request.BatchNumber)
            ? request.BatchNumber.Trim()
            : batch.BatchNumber;

        if (request.RequiresAging && request.AgingChamberId.HasValue)
        {
            batch.MarkAsTransferredToAging();

            var agingLot = BrewAgingLot.Create(
                tenantId: batch.TenantId,
                productionBatchId: batch.Id,
                productId: batch.TargetProductId,
                agingChamberId: request.AgingChamberId.Value,
                batchNumber: finalBatchNumber,
                initialQuantity: totalOutput,
                unitsCount: finalUnitsCount,
                minAgingDays: request.MinAgingDays ?? 0,
                storageLocationId: request.StorageLocationId,
                unitVolumes: validVolumes
            );

            await _dbContext.Set<BrewAgingLot>().AddAsync(agingLot, cancellationToken);
        }
        else
        {
            batch.Complete(
                totalOutput,
                finalUnitsCount,
                request.OverheadPercentage,
                finalBatchNumber
            );
        }

        DateTime? finalExpirationDate = request.ExpirationDate.HasValue
            ? DateTime.SpecifyKind(request.ExpirationDate.Value, DateTimeKind.Utc)
            : null;

        await _publisher.Publish(
            new BrewBatchCompletedEvent(
                batch.Id,
                batch.RecipeId,
                batch.DestinationWarehouseId,
                totalOutput,
                finalUnitsCount,
                request.RequiresAging,
                validVolumes,
                finalExpirationDate,
                request.UnitPrice),
            cancellationToken
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}