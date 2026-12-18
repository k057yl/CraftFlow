using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.TransferBrewBatchToAging;

public sealed class TransferBrewBatchToAgingHandler : IRequestHandler<TransferBrewBatchToAgingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public TransferBrewBatchToAgingHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(
        TransferBrewBatchToAgingCommand command,
        CancellationToken cancellationToken)
    {
        var batch = await _dbContext.BrewBatches
            .FirstOrDefaultAsync(b => b.Id == command.BrewBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<Guid>(ErrorCodes.Brewery.BATCH_NOT_FOUND);

        var chamber = await _dbContext.BrewAgingChambers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == command.Request.BrewAgingChamberId, cancellationToken);

        if (chamber is null)
            return Result.Failure<Guid>(ErrorCodes.Brewery.AGING_CHAMBER_NOT_FOUND);

        var recipe = await _dbContext.Recipes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == batch.RecipeId, cancellationToken);

        if (recipe is null)
            return Result.Failure<Guid>(ErrorCodes.Catalog.RECIPE_NOT_FOUND);

        var minAgingDays = recipe.DefaultMinAgingDays ?? 0;
        var initialVolume = command.Request.UnitVolumes is { Count: > 0 }
            ? command.Request.UnitVolumes.Sum()
            : (batch.ActualOutputQuantity > 0 ? batch.ActualOutputQuantity : batch.PlannedVolumeLiters);

        if (chamber.MaxCapacityLiters.HasValue)
        {
            var occupiedVolume = await _dbContext.BrewAgingLotItems
                .AsNoTracking()
                .Where(i => i.State == BrewAgingItemState.IN_CHAMBER &&
                            _dbContext.BrewAgingLots.Any(l =>
                                l.Id == i.BrewAgingLotId &&
                                l.AgingChamberId == chamber.Id &&
                                (l.State == BrewAgingState.IN_CHAMBER || l.State == BrewAgingState.READY_FOR_RELEASE)))
                .SumAsync(i => i.CurrentVolume, cancellationToken);

            if (occupiedVolume + initialVolume > chamber.MaxCapacityLiters.Value)
                return Result.Failure<Guid>(ErrorCodes.Brewery.INSUFFICIENT_AGING_CAPACITY);
        }

        var unitsCount = command.Request.UnitVolumes is { Count: > 0 }
            ? command.Request.UnitVolumes.Count
            : command.Request.UnitsCount;

        try
        {
            batch.MarkAsTransferredToAging();

            var lot = BrewAgingLot.Create(
                _tenantContext.TenantId,
                batch.Id,
                batch.TargetProductId,
                command.Request.BrewAgingChamberId,
                batch.BatchNumber,
                initialVolume,
                unitsCount,
                minAgingDays,
                command.Request.StorageLocationId,
                command.Request.UnitVolumes);

            _dbContext.BrewAgingLots.Add(lot);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success(lot.Id);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            return Result.Failure<Guid>(ex.Message);
        }
    }
}