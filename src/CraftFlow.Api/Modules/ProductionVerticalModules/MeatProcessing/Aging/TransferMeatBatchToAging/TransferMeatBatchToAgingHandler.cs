using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.TransferMeatBatchToAging;

public sealed class TransferMeatBatchToAgingHandler : IRequestHandler<TransferMeatBatchToAgingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public TransferMeatBatchToAgingHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(
        TransferMeatBatchToAgingCommand command,
        CancellationToken cancellationToken)
    {
        var batch = await _dbContext.MeatBatches
            .FirstOrDefaultAsync(b => b.Id == command.MeatBatchId, cancellationToken);

        if (batch is null)
            return Result.Failure<Guid>(ErrorCodes.MeatProcessing.BATCH_NOT_FOUND);

        var chamberExists = await _dbContext.MeatAgingChambers
            .AsNoTracking()
            .AnyAsync(c => c.Id == command.Request.MeatAgingChamberId, cancellationToken);

        if (!chamberExists)
            return Result.Failure<Guid>(ErrorCodes.CheeseMaking.AGING_CHAMBER_NOT_FOUND);

        var recipe = await _dbContext.Recipes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == batch.RecipeId, cancellationToken);

        if (recipe is null)
            return Result.Failure<Guid>(ErrorCodes.Catalog.RECIPE_NOT_FOUND);

        var minAgingDays = recipe.DefaultMinAgingDays ?? 0;
        var initialWeight = command.Request.ItemWeights is { Count: > 0 }
            ? command.Request.ItemWeights.Sum()
            : (batch.CurrentWeightKg ?? batch.RawMeatWeightKg);

        var unitsCount = command.Request.ItemWeights is { Count: > 0 }
            ? command.Request.ItemWeights.Count
            : command.Request.UnitsCount;

        try
        {
            batch.MarkAsTransferredToAging();

            var lot = MeatAgingLot.Create(
                _tenantContext.TenantId,
                batch.Id,
                batch.TargetProductId,
                command.Request.MeatAgingChamberId,
                batch.BatchNumber,
                initialWeight,
                unitsCount,
                minAgingDays,
                command.Request.StorageLocationId,
                command.Request.ItemWeights);

            _dbContext.MeatAgingLots.Add(lot);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success(lot.Id);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            return Result.Failure<Guid>(ex.Message);
        }
    }
}