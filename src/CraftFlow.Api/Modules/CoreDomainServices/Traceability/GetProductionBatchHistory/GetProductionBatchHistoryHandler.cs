using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Traceability;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Enums.Fermrntation;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.SharedKernel.Enums.Traceability;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Traceability.GetProductionBatchHistory;

public sealed class GetProductionBatchHistoryHandler
    : IRequestHandler<GetProductionBatchHistoryQuery, Result<List<ProductionBatchHistoryItemDto>>>
{
    private const int DEFAULT_LOOKBACK_DAYS = 30;
    private const int MAX_HISTORY_ROWS = 500;
    private const int DISCARDED_HEAD_UNITS = 1;
    private const decimal DISCARDED_ACTUAL_QUANTITY = 0m;

    private readonly AppDbContext _dbContext;

    public GetProductionBatchHistoryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<ProductionBatchHistoryItemDto>>> Handle(
        GetProductionBatchHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var fromUtc = request.FromDate.HasValue
            ? DateTime.SpecifyKind(request.FromDate.Value.Date, DateTimeKind.Utc)
            : nowUtc.AddDays(-DEFAULT_LOOKBACK_DAYS);

        var toUtc = request.ToDate.HasValue
            ? DateTime.SpecifyKind(request.ToDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc)
            : nowUtc;

        var productNames = await _dbContext.Products
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var recipeNames = await _dbContext.Recipes
            .AsNoTracking()
            .ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);

        var userNames = await _dbContext.Users
            .AsNoTracking()
            .ToDictionaryAsync(
                u => u.Id,
                u => !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName : u.Email,
                cancellationToken);

        var batchToStockLot = await _dbContext.StockLots
            .AsNoTracking()
            .Where(s => s.ProductionBatchId.HasValue)
            .GroupBy(s => s.ProductionBatchId!.Value)
            .Select(g => new { BatchId = g.Key, LotId = g.Select(x => x.Id).FirstOrDefault() })
            .ToDictionaryAsync(x => x.BatchId, x => (Guid?)x.LotId, cancellationToken);

        var result = new List<ProductionBatchHistoryItemDto>();

        if (!request.Module.HasValue || request.Module.Value == AppModule.NONE || request.Module.Value == AppModule.CHEESE_MAKING)
        {
            var cheeseQuery = _dbContext.CheeseBatches
                .AsNoTracking()
                .Where(b => b.State == BatchState.COMPLETED || b.State == BatchState.DISCARDED);

            if (request.Outcome == ProductionBatchOutcome.COMPLETED)
                cheeseQuery = cheeseQuery.Where(b => b.State == BatchState.COMPLETED);
            else if (request.Outcome == ProductionBatchOutcome.DISCARDED)
                cheeseQuery = cheeseQuery.Where(b => b.State == BatchState.DISCARDED);

            var cheeseBatches = await cheeseQuery
                .Where(b => (b.CompletedAt ?? b.StartedAt) >= fromUtc && (b.CompletedAt ?? b.StartedAt) <= toUtc)
                .ToListAsync(cancellationToken);

            foreach (var b in cheeseBatches)
            {
                var outcome = b.State == BatchState.DISCARDED
                    ? ProductionBatchOutcome.DISCARDED
                    : ProductionBatchOutcome.COMPLETED;

                var responsible = b.ResponsibleUserId.HasValue
                    ? userNames.GetValueOrDefault(b.ResponsibleUserId.Value, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME)
                    : DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME;

                result.Add(new ProductionBatchHistoryItemDto(
                    BatchId: b.Id,
                    BatchNumber: b.Name,
                    Module: AppModule.CHEESE_MAKING,
                    ProductName: productNames.GetValueOrDefault(b.TargetProductId, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME),
                    RecipeName: recipeNames.GetValueOrDefault(b.RecipeId, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME),
                    Outcome: outcome,
                    PlannedQuantity: b.PlannedOutputQuantity,
                    ActualQuantity: b.ActualOutputQuantity,
                    UnitsCount: b.UnitsCount,
                    StartedAtUtc: b.StartedAt,
                    FinishedAtUtc: b.CompletedAt ?? b.StartedAt,
                    DiscardReason: b.DiscardReason,
                    ResponsibleUserDisplay: responsible,
                    OutputStockLotId: outcome == ProductionBatchOutcome.COMPLETED
                        ? batchToStockLot.GetValueOrDefault(b.Id)
                        : null
                ));
            }

            if (request.Outcome != ProductionBatchOutcome.COMPLETED)
            {
                var discardedAgingItems = await (
                    from item in _dbContext.CheeseAgingLotItems.AsNoTracking()
                    join lot in _dbContext.CheeseAgingLots.AsNoTracking() on item.AgingLotId equals lot.Id
                    where item.State == AgingItemState.DISCARDED
                          && (lot.ActualReleaseDate ?? lot.PlacedAt) >= fromUtc
                          && (lot.ActualReleaseDate ?? lot.PlacedAt) <= toUtc
                    select new
                    {
                        item.ItemNumber,
                        item.InitialWeight,
                        item.DiscardReason,
                        LotId = lot.Id,
                        lot.ProductionBatchId,
                        lot.ProductId,
                        lot.PlacedAt,
                        lot.ActualReleaseDate
                    }
                ).ToListAsync(cancellationToken);

                if (discardedAgingItems.Count > 0)
                {
                    var parentBatchIds = discardedAgingItems
                        .Select(x => x.ProductionBatchId)
                        .Where(id => id != Guid.Empty)
                        .Distinct()
                        .ToList();

                    var parentBatches = await _dbContext.CheeseBatches
                        .AsNoTracking()
                        .Where(b => parentBatchIds.Contains(b.Id))
                        .ToDictionaryAsync(b => b.Id, cancellationToken);

                    foreach (var d in discardedAgingItems)
                    {
                        parentBatches.TryGetValue(d.ProductionBatchId, out var parentBatch);

                        var responsible = parentBatch?.ResponsibleUserId is Guid respId
                            ? userNames.GetValueOrDefault(respId, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME)
                            : DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME;

                        var recipeName = parentBatch != null
                            ? recipeNames.GetValueOrDefault(parentBatch.RecipeId, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME)
                            : DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME;

                        result.Add(new ProductionBatchHistoryItemDto(
                            BatchId: d.ProductionBatchId != Guid.Empty ? d.ProductionBatchId : d.LotId,
                            BatchNumber: d.ItemNumber,
                            Module: AppModule.CHEESE_MAKING,
                            ProductName: productNames.GetValueOrDefault(d.ProductId, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME),
                            RecipeName: recipeName,
                            Outcome: ProductionBatchOutcome.DISCARDED,
                            PlannedQuantity: d.InitialWeight,
                            ActualQuantity: DISCARDED_ACTUAL_QUANTITY,
                            UnitsCount: DISCARDED_HEAD_UNITS,
                            StartedAtUtc: d.PlacedAt,
                            FinishedAtUtc: d.ActualReleaseDate ?? d.PlacedAt,
                            DiscardReason: d.DiscardReason,
                            ResponsibleUserDisplay: responsible,
                            OutputStockLotId: null
                        ));
                    }
                }
            }
        }

        if (!request.Module.HasValue || request.Module.Value == AppModule.NONE || request.Module.Value == AppModule.BREWERY)
        {
            var brewQuery = _dbContext.BrewBatches
                .AsNoTracking()
                .Where(b => b.Stage == BrewStage.COMPLETED || b.Stage == BrewStage.DISCARDED);

            if (request.Outcome == ProductionBatchOutcome.COMPLETED)
                brewQuery = brewQuery.Where(b => b.Stage == BrewStage.COMPLETED);
            else if (request.Outcome == ProductionBatchOutcome.DISCARDED)
                brewQuery = brewQuery.Where(b => b.Stage == BrewStage.DISCARDED);

            var brewBatches = await brewQuery
                .Where(b => (b.DiscardedAt ?? b.CompletedAt ?? b.StartedAt) >= fromUtc
                         && (b.DiscardedAt ?? b.CompletedAt ?? b.StartedAt) <= toUtc)
                .ToListAsync(cancellationToken);

            foreach (var b in brewBatches)
            {
                var outcome = b.Stage == BrewStage.DISCARDED
                    ? ProductionBatchOutcome.DISCARDED
                    : ProductionBatchOutcome.COMPLETED;

                var finishedAt = outcome == ProductionBatchOutcome.DISCARDED
                    ? (b.DiscardedAt ?? b.StartedAt)
                    : (b.CompletedAt ?? b.StartedAt);

                var responsible = b.ResponsibleUserId.HasValue
                    ? userNames.GetValueOrDefault(b.ResponsibleUserId.Value, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME)
                    : DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME;

                result.Add(new ProductionBatchHistoryItemDto(
                    BatchId: b.Id,
                    BatchNumber: b.BatchNumber,
                    Module: AppModule.BREWERY,
                    ProductName: productNames.GetValueOrDefault(b.TargetProductId, b.RecipeName),
                    RecipeName: b.RecipeName,
                    Outcome: outcome,
                    PlannedQuantity: b.PlannedVolumeLiters,
                    ActualQuantity: b.ActualOutputQuantity,
                    UnitsCount: b.UnitsCount,
                    StartedAtUtc: b.StartedAt,
                    FinishedAtUtc: finishedAt,
                    DiscardReason: b.DiscardReason,
                    ResponsibleUserDisplay: responsible,
                    OutputStockLotId: outcome == ProductionBatchOutcome.COMPLETED
                        ? batchToStockLot.GetValueOrDefault(b.Id)
                        : null
                ));
            }
        }

        if (!request.Module.HasValue || request.Module.Value == AppModule.NONE || request.Module.Value == AppModule.FERMENTATION)
        {
            var fermQuery = _dbContext.FermentationBatches
                .AsNoTracking()
                .Where(b => b.Stage == FermentationStage.COMPLETED || b.Stage == FermentationStage.DISCARDED);

            if (request.Outcome == ProductionBatchOutcome.COMPLETED)
                fermQuery = fermQuery.Where(b => b.Stage == FermentationStage.COMPLETED);
            else if (request.Outcome == ProductionBatchOutcome.DISCARDED)
                fermQuery = fermQuery.Where(b => b.Stage == FermentationStage.DISCARDED);

            var fermBatches = await fermQuery
                .Where(b => (b.DiscardedAt ?? b.CompletedAt ?? b.StartedAt) >= fromUtc
                         && (b.DiscardedAt ?? b.CompletedAt ?? b.StartedAt) <= toUtc)
                .ToListAsync(cancellationToken);

            foreach (var b in fermBatches)
            {
                var outcome = b.Stage == FermentationStage.DISCARDED
                    ? ProductionBatchOutcome.DISCARDED
                    : ProductionBatchOutcome.COMPLETED;

                var finishedAt = outcome == ProductionBatchOutcome.DISCARDED
                    ? (b.DiscardedAt ?? b.StartedAt)
                    : (b.CompletedAt ?? b.StartedAt);

                var responsible = b.ResponsibleUserId.HasValue
                    ? userNames.GetValueOrDefault(b.ResponsibleUserId.Value, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME)
                    : DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME;

                result.Add(new ProductionBatchHistoryItemDto(
                    BatchId: b.Id,
                    BatchNumber: b.BatchNumber,
                    Module: AppModule.FERMENTATION,
                    ProductName: productNames.GetValueOrDefault(b.TargetProductId, b.RecipeName),
                    RecipeName: b.RecipeName,
                    Outcome: outcome,
                    PlannedQuantity: b.SubstrateWeightKg,
                    ActualQuantity: b.ActualOutputQuantity,
                    UnitsCount: b.UnitsCount,
                    StartedAtUtc: b.StartedAt,
                    FinishedAtUtc: finishedAt,
                    DiscardReason: b.DiscardReason,
                    ResponsibleUserDisplay: responsible,
                    OutputStockLotId: outcome == ProductionBatchOutcome.COMPLETED
                        ? batchToStockLot.GetValueOrDefault(b.Id)
                        : null
                ));
            }
        }

        if (!request.Module.HasValue || request.Module.Value == AppModule.NONE || request.Module.Value == AppModule.MEAT_PROCESSING)
        {
            var meatQuery = _dbContext.MeatBatches
                .AsNoTracking()
                .Where(b => b.Stage == MeatBatchStage.COMPLETED || b.Stage == MeatBatchStage.DISCARDED);

            if (request.Outcome == ProductionBatchOutcome.COMPLETED)
                meatQuery = meatQuery.Where(b => b.Stage == MeatBatchStage.COMPLETED);
            else if (request.Outcome == ProductionBatchOutcome.DISCARDED)
                meatQuery = meatQuery.Where(b => b.Stage == MeatBatchStage.DISCARDED);

            var meatBatches = await meatQuery
                .Where(b => (b.DiscardedAt ?? b.CompletedAt ?? b.StartedAt) >= fromUtc
                         && (b.DiscardedAt ?? b.CompletedAt ?? b.StartedAt) <= toUtc)
                .ToListAsync(cancellationToken);

            foreach (var b in meatBatches)
            {
                var outcome = b.Stage == MeatBatchStage.DISCARDED
                    ? ProductionBatchOutcome.DISCARDED
                    : ProductionBatchOutcome.COMPLETED;

                var finishedAt = outcome == ProductionBatchOutcome.DISCARDED
                    ? (b.DiscardedAt ?? b.StartedAt)
                    : (b.CompletedAt ?? b.StartedAt);

                var responsible = b.ResponsibleUserId.HasValue
                    ? userNames.GetValueOrDefault(b.ResponsibleUserId.Value, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME)
                    : DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME;

                result.Add(new ProductionBatchHistoryItemDto(
                    BatchId: b.Id,
                    BatchNumber: b.BatchNumber,
                    Module: AppModule.MEAT_PROCESSING,
                    ProductName: productNames.GetValueOrDefault(b.TargetProductId, b.RecipeName),
                    RecipeName: b.RecipeName,
                    Outcome: outcome,
                    PlannedQuantity: b.RawMeatWeightKg,
                    ActualQuantity: b.ActualOutputQuantity,
                    UnitsCount: b.UnitsCount,
                    StartedAtUtc: b.StartedAt,
                    FinishedAtUtc: finishedAt,
                    DiscardReason: b.DiscardReason,
                    ResponsibleUserDisplay: responsible,
                    OutputStockLotId: outcome == ProductionBatchOutcome.COMPLETED
                        ? batchToStockLot.GetValueOrDefault(b.Id)
                        : null
                ));
            }
        }

        var ordered = result
            .OrderByDescending(x => x.FinishedAtUtc)
            .Take(MAX_HISTORY_ROWS)
            .ToList();

        return Result.Success(ordered);
    }
}