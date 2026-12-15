using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Finance.Costing.GetBatchCost;

public class GetBatchCostHandler : IRequestHandler<GetBatchCostQuery, Result<BatchCostDto>>
{
    private const decimal HUNDRED_PERCENT = 100m;
    private const int COST_ROUNDING_DECIMALS = 4;

    private readonly AppDbContext _dbContext;

    public GetBatchCostHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<BatchCostDto>> Handle(GetBatchCostQuery request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.CheeseBatches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.BatchId, cancellationToken);

        if (batch != null)
        {
            var recipe = await _dbContext.Recipes
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == batch.RecipeId, cancellationToken);

            if (recipe == null || recipe.TargetOutputQuantity <= 0)
                return Result.Failure<BatchCostDto>(Error.NotFound(ErrorCodes.General.NOT_FOUND));

            var consumedIngredients = await _dbContext.CheeseConsumedIngredients
                .AsNoTracking()
                .Where(ci => ci.CheeseBatchId == batch.Id)
                .ToListAsync(cancellationToken);

            var lotIds = consumedIngredients.Select(ci => ci.StockLotId).Distinct().ToList();
            var lotPrices = await _dbContext.StockLots
                .AsNoTracking()
                .Where(sl => lotIds.Contains(sl.Id))
                .ToDictionaryAsync(sl => sl.Id, sl => sl.UnitPrice, cancellationToken);

            decimal totalRawMaterialCost = consumedIngredients
                .Sum(ci => Math.Round(ci.Quantity * lotPrices.GetValueOrDefault(ci.StockLotId, 0m), COST_ROUNDING_DECIMALS));

            var totalCostWithOverhead = batch.CalculateTotalCost(totalRawMaterialCost);
            var outputQuantity = batch.ActualOutputQuantity > 0 ? batch.ActualOutputQuantity : batch.PlannedOutputQuantity;
            var unitCost = outputQuantity > 0 ? totalCostWithOverhead / outputQuantity : 0m;
            var recipeName = recipe.Name ?? DomainConstants.Defaults.DEFAULT_MATERIAL_NAME;

            return Result.Success(new BatchCostDto(
                batch.Id,
                recipeName,
                batch.PlannedOutputQuantity,
                batch.ActualOutputQuantity,
                totalRawMaterialCost,
                totalCostWithOverhead,
                batch.OverheadPercentage,
                unitCost));
        }

        var fermBatch = await _dbContext.FermentationBatches
            .AsNoTracking()
            .Include(b => b.ConsumedIngredients)
            .FirstOrDefaultAsync(b => b.Id == request.BatchId, cancellationToken);

        if (fermBatch == null)
            return Result.Failure<BatchCostDto>(Error.NotFound(ErrorCodes.Production.BATCH_NOT_FOUND));

        var fermLotIds = fermBatch.ConsumedIngredients.Select(ci => ci.StockLotId).Distinct().ToList();
        var fermLotPrices = await _dbContext.StockLots
            .AsNoTracking()
            .Where(sl => fermLotIds.Contains(sl.Id))
            .ToDictionaryAsync(sl => sl.Id, sl => sl.UnitPrice, cancellationToken);

        decimal fermRawCost = fermBatch.ConsumedIngredients
            .Sum(ci => Math.Round(ci.Quantity * fermLotPrices.GetValueOrDefault(ci.StockLotId, 0m), COST_ROUNDING_DECIMALS));

        decimal overheadPct = fermBatch.OverheadPercentage ?? 0m;
        decimal fermTotalCost = Math.Round(fermRawCost * (1m + overheadPct / HUNDRED_PERCENT), COST_ROUNDING_DECIMALS);
        decimal fermOutput = fermBatch.ActualOutputQuantity > 0 ? fermBatch.ActualOutputQuantity : fermBatch.SubstrateWeightKg;
        decimal fermUnitCost = fermOutput > 0 ? fermTotalCost / fermOutput : 0m;

        return Result.Success(new BatchCostDto(
            fermBatch.Id,
            fermBatch.RecipeName,
            fermBatch.SubstrateWeightKg,
            fermBatch.ActualOutputQuantity,
            fermRawCost,
            fermTotalCost,
            fermBatch.OverheadPercentage,
            fermUnitCost));
    }
}