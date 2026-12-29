namespace CraftFlow.SharedKernel.Dtos.MRP;

public sealed record MrpManualPlanItemDto(
    Guid RecipeId,
    decimal PlannedQuantity
);

public sealed record CalculateMrpRequestDto(
    bool IncludeCustomerOrders,
    DateTime? OrdersFromUtc,
    DateTime? OrdersToUtc,
    List<MrpManualPlanItemDto> ManualPlans
);

public sealed record ProductDemandSummaryDto(
    Guid ProductId,
    string ProductName,
    string UnitCode,
    decimal OrderedQuantity,
    decimal InStockQuantity,
    decimal InProductionQuantity,
    decimal ShortageToProduceQuantity
);

public sealed record SummaryRequirementDto(
    Guid RawMaterialId,
    string RawMaterialName,
    string UnitCode,
    decimal TotalRequiredQuantity,
    decimal CurrentStockQuantity,
    decimal OnOrderQuantity,
    decimal ShortageQuantity,
    Guid? SuggestedSupplierId,
    decimal SuggestedUnitPrice
);

public sealed record MrpReportDto(
    DateTime GeneratedAt,
    List<ProductDemandSummaryDto> ProductDemands,
    List<SummaryRequirementDto> SummaryRequirements
);

public sealed record MrpPurchaseItemRequestDto(
    Guid RawMaterialId,
    decimal Quantity,
    decimal UnitPrice
);

public sealed record MrpSupplierOrderGroupDto(
    Guid SupplierId,
    List<MrpPurchaseItemRequestDto> Items
);

public sealed record CreateProcurementFromMrpCommand(
    Guid WarehouseId,
    List<MrpSupplierOrderGroupDto> SupplierOrders
);