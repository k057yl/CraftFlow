using CraftFlow.SharedKernel.Enums.Analytics;

namespace CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;
public record DashboardAttentionItemDto(
    DashboardAttentionCategory Category,
    string CategoryKey,
    string Title,
    DateTime DueDate,
    bool IsOverdue,
    Guid? EntityId = null
);

public record DashboardSummaryDto(
    int TotalProducts,
    int TotalRecipes,
    int TotalCustomers,
    int ActiveCheeseBatchesCount,
    int ActiveFermentationBatchesCount,
    int ActiveBrewBatchesCount,
    int ActiveMeatBatchesCount,
    int ActiveAgingLotsCount,
    int CompletedBatchesInPeriodCount,
    int DiscardedBatchesInPeriodCount,
    int RawMaterialLotsCount,
    int FinishedProductLotsCount,
    decimal TotalSalesRevenue,
    int SalesOrdersCount,
    decimal AverageOrderValue,
    decimal TotalDiscountsGiven,
    decimal? RevenueDeltaPercentage,
    decimal? OrdersDeltaPercentage,
    int ExpiringStockLotsCount,
    int OverdueSanitationTasksCount,
    int ReadyForReleaseAgingLotsCount,
    int PendingProcurementsCount,
    List<TopProductSalesDto> TopSellingProducts,
    List<DashboardAttentionItemDto> AttentionItems
);

public record TopProductSalesDto(
    string ProductName,
    decimal TotalQuantitySold,
    decimal TotalRevenue
);