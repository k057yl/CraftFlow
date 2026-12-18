using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;
using CraftFlow.SharedKernel.Enums.Analytics;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Enums.Fermrntation;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Analytics.GetDashboardSummary;

public sealed class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, Result<DashboardSummaryDto>>
{
    private const int DEFAULT_PERIOD_DAYS = 30;
    private const int EXPIRATION_WARNING_DAYS = 7;
    private const int SANITATION_WARNING_DAYS = 2;
    private const int TOP_PRODUCTS_LIMIT = 5;
    private const int ATTENTION_ITEMS_LIMIT = 12;
    private const decimal PERCENTAGE_MULTIPLIER = 100m;

    private const int PURCHASE_STATUS_RECEIVED = 3;
    private const int PURCHASE_STATUS_CANCELLED = 4;

    private const string ATT_CATEGORY_EXPIRING = "DASH_ATT_EXPIRING";
    private const string ATT_CATEGORY_SANITATION = "DASH_ATT_SANITATION";
    private const string ATT_CATEGORY_AGING_READY = "DASH_ATT_AGING_READY";

    private readonly AppDbContext _dbContext;

    public GetDashboardSummaryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<DashboardSummaryDto>> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var fromUtc = request.FromDate.HasValue
            ? DateTime.SpecifyKind(request.FromDate.Value.Date, DateTimeKind.Utc)
            : nowUtc.AddDays(-DEFAULT_PERIOD_DAYS);

        var toUtc = request.ToDate.HasValue
            ? DateTime.SpecifyKind(request.ToDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc)
            : nowUtc;

        var periodSpan = toUtc - fromUtc;
        var prevToUtc = fromUtc.AddTicks(-1);
        var prevFromUtc = prevToUtc - periodSpan;

        var totalProducts = await _dbContext.Products.AsNoTracking().CountAsync(cancellationToken);
        var totalRecipes = await _dbContext.Recipes.AsNoTracking().CountAsync(cancellationToken);
        var totalCustomers = await _dbContext.Customers.AsNoTracking().CountAsync(cancellationToken);

        var activeCheeseBatches = await _dbContext.CheeseBatches
            .AsNoTracking()
            .CountAsync(b => b.State == BatchState.DRAFT
                          || b.State == BatchState.IN_PROGRESS
                          || b.State == BatchState.READY_FOR_AGING, cancellationToken);

        var activeFermentationBatches = await _dbContext.FermentationBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == FermentationStage.ACTIVE_WARM
                          || b.Stage == FermentationStage.COLD_RETARDATION, cancellationToken);

        var activeBrewBatches = await _dbContext.BrewBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == BrewStage.BREWING_AND_PRIMARY
                          || b.Stage == BrewStage.IN_AGING, cancellationToken);

        var activeMeatBatches = await _dbContext.MeatBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == MeatBatchStage.CURING_SALTING
                          || b.Stage == MeatBatchStage.IN_AGING, cancellationToken);

        var activeCheeseAgingLots = await _dbContext.CheeseAgingLots
            .AsNoTracking()
            .CountAsync(l => l.State == AgingState.IN_CHAMBER
                          || l.State == AgingState.READY_FOR_RELEASE, cancellationToken);

        var activeBrewAgingLots = await _dbContext.BrewAgingLots
            .AsNoTracking()
            .CountAsync(l => l.State == BrewAgingState.IN_CHAMBER
                          || l.State == BrewAgingState.READY_FOR_RELEASE, cancellationToken);

        var activeAgingLots = activeCheeseAgingLots + activeBrewAgingLots;

        var completedCheeseInPeriod = await _dbContext.CheeseBatches
            .AsNoTracking()
            .CountAsync(b => b.State == BatchState.COMPLETED
                          && b.CompletedAt.HasValue
                          && b.CompletedAt.Value >= fromUtc
                          && b.CompletedAt.Value <= toUtc, cancellationToken);

        var completedFermInPeriod = await _dbContext.FermentationBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == FermentationStage.COMPLETED
                          && b.CompletedAt.HasValue
                          && b.CompletedAt.Value >= fromUtc
                          && b.CompletedAt.Value <= toUtc, cancellationToken);

        var completedBrewInPeriod = await _dbContext.BrewBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == BrewStage.COMPLETED
                          && b.CompletedAt.HasValue
                          && b.CompletedAt.Value >= fromUtc
                          && b.CompletedAt.Value <= toUtc, cancellationToken);

        var completedMeatInPeriod = await _dbContext.MeatBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == MeatBatchStage.COMPLETED
                          && b.CompletedAt.HasValue
                          && b.CompletedAt.Value >= fromUtc
                          && b.CompletedAt.Value <= toUtc, cancellationToken);

        var discardedCheeseInPeriod = await _dbContext.CheeseBatches
            .AsNoTracking()
            .CountAsync(b => b.State == BatchState.DISCARDED
                          && b.CompletedAt.HasValue
                          && b.CompletedAt.Value >= fromUtc
                          && b.CompletedAt.Value <= toUtc, cancellationToken);

        var discardedFermInPeriod = await _dbContext.FermentationBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == FermentationStage.DISCARDED
                          && b.DiscardedAt.HasValue
                          && b.DiscardedAt.Value >= fromUtc
                          && b.DiscardedAt.Value <= toUtc, cancellationToken);

        var discardedBrewInPeriod = await _dbContext.BrewBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == BrewStage.DISCARDED
                          && b.DiscardedAt.HasValue
                          && b.DiscardedAt.Value >= fromUtc
                          && b.DiscardedAt.Value <= toUtc, cancellationToken);

        var discardedMeatInPeriod = await _dbContext.MeatBatches
            .AsNoTracking()
            .CountAsync(b => b.Stage == MeatBatchStage.DISCARDED
                          && b.DiscardedAt.HasValue
                          && b.DiscardedAt.Value >= fromUtc
                          && b.DiscardedAt.Value <= toUtc, cancellationToken);

        var rawLotsCount = await _dbContext.StockLots
            .AsNoTracking()
            .CountAsync(s => s.ProductionBatchId == null && s.Quantity > 0, cancellationToken);

        var finishedLotsCount = await _dbContext.StockLots
            .AsNoTracking()
            .CountAsync(s => s.ProductionBatchId != null && s.Quantity > 0, cancellationToken);

        var periodOrders = await _dbContext.SalesOrders
            .AsNoTracking()
            .Where(o => o.CreatedAt >= fromUtc
                     && o.CreatedAt <= toUtc
                     && o.Status != OrderState.Cancelled)
            .Select(o => new { o.TotalAmount, o.DiscountAmount })
            .ToListAsync(cancellationToken);

        var prevPeriodOrders = await _dbContext.SalesOrders
            .AsNoTracking()
            .Where(o => o.CreatedAt >= prevFromUtc
                     && o.CreatedAt <= prevToUtc
                     && o.Status != OrderState.Cancelled)
            .Select(o => o.TotalAmount)
            .ToListAsync(cancellationToken);

        var salesOrdersCount = periodOrders.Count;
        var totalRevenue = periodOrders.Sum(o => o.TotalAmount);
        var totalDiscounts = periodOrders.Sum(o => o.DiscountAmount);
        var avgOrderValue = salesOrdersCount > 0 ? Math.Round(totalRevenue / salesOrdersCount, 2) : 0m;

        var prevRevenue = prevPeriodOrders.Sum();
        var prevOrdersCount = prevPeriodOrders.Count;

        decimal? revenueDeltaPercentage = prevRevenue > 0m
            ? Math.Round(((totalRevenue - prevRevenue) / prevRevenue) * PERCENTAGE_MULTIPLIER, 1)
            : null;

        decimal? ordersDeltaPercentage = prevOrdersCount > 0
            ? Math.Round(((decimal)(salesOrdersCount - prevOrdersCount) / prevOrdersCount) * PERCENTAGE_MULTIPLIER, 1)
            : null;

        var expirationThreshold = nowUtc.AddDays(EXPIRATION_WARNING_DAYS);
        var expiringLots = await _dbContext.StockLots
            .AsNoTracking()
            .Where(s => s.ExpirationDate.HasValue
                     && s.ExpirationDate.Value <= expirationThreshold
                     && s.Quantity > 0)
            .Select(s => new { s.Id, s.ItemId, ExpirationDate = s.ExpirationDate!.Value })
            .ToListAsync(cancellationToken);

        var overdueSanitationCount = await _dbContext.StorageLocations
            .AsNoTracking()
            .CountAsync(l => l.NextWashDueDate.HasValue && l.NextWashDueDate.Value < nowUtc, cancellationToken);

        var readyForReleaseCheeseLots = await _dbContext.CheeseAgingLots
            .AsNoTracking()
            .Where(l => (l.State == AgingState.IN_CHAMBER || l.State == AgingState.READY_FOR_RELEASE)
                     && l.TargetReleaseDate <= nowUtc)
            .Select(l => new { l.Id, l.BatchNumber, l.ProductId, l.TargetReleaseDate })
            .ToListAsync(cancellationToken);

        var readyForReleaseBrewLots = await _dbContext.BrewAgingLots
            .AsNoTracking()
            .Where(l => (l.State == BrewAgingState.IN_CHAMBER || l.State == BrewAgingState.READY_FOR_RELEASE)
                     && l.TargetReleaseDate <= nowUtc)
            .Select(l => new { l.Id, l.BatchNumber, l.ProductId, l.TargetReleaseDate })
            .ToListAsync(cancellationToken);

        var readyForReleaseLots = readyForReleaseCheeseLots
            .Concat(readyForReleaseBrewLots)
            .ToList();

        var pendingProcurementsCount = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .CountAsync(p => (int)p.Status != PURCHASE_STATUS_RECEIVED
                          && (int)p.Status != PURCHASE_STATUS_CANCELLED, cancellationToken);

        var productNames = await _dbContext.Products
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var rawMaterialNames = await _dbContext.RawMaterials
            .AsNoTracking()
            .ToDictionaryAsync(rm => rm.Id, rm => rm.Name, cancellationToken);

        var topSalesRaw = await _dbContext.SalesOrders
            .AsNoTracking()
            .Where(o => o.CreatedAt >= fromUtc
                     && o.CreatedAt <= toUtc
                     && o.Status != OrderState.Cancelled)
            .SelectMany(o => o.Items)
            .Join(_dbContext.StockLots.AsNoTracking(),
                item => item.StockLotId,
                lot => lot.Id,
                (item, lot) => new { lot.ItemId, item.Quantity, item.LineTotalAmount })
            .GroupBy(x => x.ItemId)
            .Select(g => new
            {
                ProductId = g.Key,
                TotalQty = g.Sum(x => x.Quantity),
                TotalRev = g.Sum(x => x.LineTotalAmount)
            })
            .OrderByDescending(x => x.TotalRev)
            .Take(TOP_PRODUCTS_LIMIT)
            .ToListAsync(cancellationToken);

        var topSellingProducts = topSalesRaw
            .Select(x => new TopProductSalesDto(
                ProductName: productNames.GetValueOrDefault(x.ProductId, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME),
                TotalQuantitySold: x.TotalQty,
                TotalRevenue: x.TotalRev))
            .ToList();

        var attentionItems = new List<DashboardAttentionItemDto>();

        foreach (var lot in expiringLots)
        {
            var title = productNames.TryGetValue(lot.ItemId, out var pName)
                ? pName
                : rawMaterialNames.GetValueOrDefault(lot.ItemId, DomainConstants.Catalog.UNKNOWN_MATERIAL_NAME);

            attentionItems.Add(new DashboardAttentionItemDto(
                Category: DashboardAttentionCategory.EXPIRING_STOCK,
                CategoryKey: ATT_CATEGORY_EXPIRING,
                Title: title,
                DueDate: lot.ExpirationDate,
                IsOverdue: lot.ExpirationDate < nowUtc,
                EntityId: lot.Id));
        }

        var sanitationThreshold = nowUtc.AddDays(SANITATION_WARNING_DAYS);
        var dueLocations = await _dbContext.StorageLocations
            .AsNoTracking()
            .Where(l => l.NextWashDueDate.HasValue && l.NextWashDueDate.Value <= sanitationThreshold)
            .Select(l => new { l.Id, l.Name, DueDate = l.NextWashDueDate!.Value })
            .ToListAsync(cancellationToken);

        foreach (var loc in dueLocations)
        {
            attentionItems.Add(new DashboardAttentionItemDto(
                Category: DashboardAttentionCategory.SANITATION_DUE,
                CategoryKey: ATT_CATEGORY_SANITATION,
                Title: loc.Name,
                DueDate: loc.DueDate,
                IsOverdue: loc.DueDate < nowUtc,
                EntityId: loc.Id));
        }

        foreach (var agingLot in readyForReleaseLots)
        {
            var prodName = productNames.GetValueOrDefault(agingLot.ProductId, string.Empty);
            var title = string.IsNullOrWhiteSpace(prodName)
                ? agingLot.BatchNumber
                : $"{agingLot.BatchNumber} — {prodName}";

            attentionItems.Add(new DashboardAttentionItemDto(
                Category: DashboardAttentionCategory.AGING_READY,
                CategoryKey: ATT_CATEGORY_AGING_READY,
                Title: title,
                DueDate: agingLot.TargetReleaseDate,
                IsOverdue: true,
                EntityId: agingLot.Id));
        }

        var sortedAttention = attentionItems
            .OrderBy(i => i.DueDate)
            .Take(ATTENTION_ITEMS_LIMIT)
            .ToList();

        var summary = new DashboardSummaryDto(
            TotalProducts: totalProducts,
            TotalRecipes: totalRecipes,
            TotalCustomers: totalCustomers,
            ActiveCheeseBatchesCount: activeCheeseBatches,
            ActiveFermentationBatchesCount: activeFermentationBatches,
            ActiveBrewBatchesCount: activeBrewBatches,
            ActiveMeatBatchesCount: activeMeatBatches,
            ActiveAgingLotsCount: activeAgingLots,
            CompletedBatchesInPeriodCount: completedCheeseInPeriod + completedFermInPeriod + completedBrewInPeriod + completedMeatInPeriod,
            DiscardedBatchesInPeriodCount: discardedCheeseInPeriod + discardedFermInPeriod + discardedBrewInPeriod + discardedMeatInPeriod,
            RawMaterialLotsCount: rawLotsCount,
            FinishedProductLotsCount: finishedLotsCount,
            TotalSalesRevenue: totalRevenue,
            SalesOrdersCount: salesOrdersCount,
            AverageOrderValue: avgOrderValue,
            TotalDiscountsGiven: totalDiscounts,
            RevenueDeltaPercentage: revenueDeltaPercentage,
            OrdersDeltaPercentage: ordersDeltaPercentage,
            ExpiringStockLotsCount: expiringLots.Count,
            OverdueSanitationTasksCount: overdueSanitationCount,
            ReadyForReleaseAgingLotsCount: readyForReleaseLots.Count,
            PendingProcurementsCount: pendingProcurementsCount,
            TopSellingProducts: topSellingProducts,
            AttentionItems: sortedAttention
        );

        return Result.Success(summary);
    }
}