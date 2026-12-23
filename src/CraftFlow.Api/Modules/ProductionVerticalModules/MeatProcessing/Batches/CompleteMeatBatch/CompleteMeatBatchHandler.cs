using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.Events;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.CompleteMeatBatch;

public sealed class CompleteMeatBatchHandler : IRequestHandler<CompleteMeatBatchCommand, Result>
{
    private readonly AppDbContext _dbContext;
    private readonly IPublisher _publisher;

    public CompleteMeatBatchHandler(AppDbContext dbContext, IPublisher publisher)
    {
        _dbContext = dbContext;
        _publisher = publisher;
    }

    public async Task<Result> Handle(CompleteMeatBatchCommand command, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.MeatBatches
            .FirstOrDefaultAsync(b => b.Id == command.BatchId, cancellationToken);

        if (batch is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeatProcessing.BATCH_NOT_FOUND));

        var validWeights = command.Request.ItemWeights?.Where(w => w > 0).ToList();
        decimal totalOutput = validWeights is { Count: > 0 }
            ? validWeights.Sum()
            : command.Request.ActualOutputQuantity;

        int finalUnitsCount = validWeights is { Count: > 0 }
            ? validWeights.Count
            : Math.Max(1, command.Request.UnitsCount);

        if (totalOutput <= 0)
            return Result.Failure(Error.Validation(ErrorCodes.General.INVALID_AMOUNT));

        if (command.Request.RequiresAging && (!command.Request.MeatAgingChamberId.HasValue || command.Request.MeatAgingChamberId.Value == Guid.Empty))
            return Result.Failure(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));

        try
        {
            if (batch.EquipmentLocationId != Guid.Empty)
            {
                var equipmentLocation = await _dbContext.StorageLocations
                    .FirstOrDefaultAsync(l => l.Id == batch.EquipmentLocationId, cancellationToken);

                equipmentLocation?.ReleaseFromProduction();
            }

            var finalBatchNumber = !string.IsNullOrWhiteSpace(command.Request.BatchNumber)
                ? command.Request.BatchNumber.Trim()
                : batch.BatchNumber;

            if (command.Request.RequiresAging && command.Request.MeatAgingChamberId.HasValue)
            {
                batch.MarkAsTransferredToAging();

                var agingLot = MeatAgingLot.Create(
                    tenantId: batch.TenantId,
                    productionBatchId: batch.Id,
                    productId: batch.TargetProductId,
                    meatAgingChamberId: command.Request.MeatAgingChamberId.Value,
                    batchNumber: finalBatchNumber,
                    initialQuantityKg: totalOutput,
                    unitsCount: finalUnitsCount,
                    minAgingDays: command.Request.MinAgingDays ?? 0,
                    storageLocationId: command.Request.StorageLocationId,
                    itemWeights: validWeights
                );

                await _dbContext.Set<MeatAgingLot>().AddAsync(agingLot, cancellationToken);
            }
            else
            {
                batch.Complete(
                    totalOutput,
                    finalUnitsCount,
                    command.Request.OverheadPercentage,
                    finalBatchNumber);
            }

            DateTime? finalExpirationDate = command.Request.ExpirationDate.HasValue
                ? DateTime.SpecifyKind(command.Request.ExpirationDate.Value, DateTimeKind.Utc)
                : null;

            await _publisher.Publish(
                new MeatBatchCompletedEvent(
                    batch.Id,
                    batch.RecipeId,
                    batch.DestinationWarehouseId,
                    totalOutput,
                    finalUnitsCount,
                    command.Request.RequiresAging,
                    validWeights,
                    finalExpirationDate,
                    command.Request.UnitPrice),
                cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}