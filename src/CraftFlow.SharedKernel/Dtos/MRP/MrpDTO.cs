namespace CraftFlow.SharedKernel.Dtos.MRP;
public sealed record BatchMaterialRequirementDto(
    Guid RawMaterialId,
    string RawMaterialName,
    decimal TotalRequiredQuantity,
    decimal CurrentStockQuantity,
    decimal ShortageQuantity
);

public sealed record BatchMrpGroupDto(
    Guid BatchId,
    string BatchName,
    string RecipeName,
    decimal PlannedOutputQuantity,
    DateTime? ScheduledAt,
    List<BatchMaterialRequirementDto> Ingredients
);

public sealed record MaterialRequirementDto(
    Guid RawMaterialId,
    string RawMaterialName,
    decimal TotalRequiredQuantity,
    decimal CurrentStockQuantity,
    decimal ShortageQuantity,
    decimal SuggestedPurchaseQuantity
);

public sealed record MrpPurchaseItemRequestDto(
    Guid RawMaterialId,
    decimal Quantity
);

public sealed record MrpReportDto(
    DateTime GeneratedAt,
    List<BatchMrpGroupDto> Batches,
    List<SummaryRequirementDto> SummaryRequirements
);

public sealed record SummaryRequirementDto(
    Guid RawMaterialId,
    string RawMaterialName,
    decimal TotalRequiredQuantity,
    decimal CurrentStockQuantity,
    decimal ShortageQuantity,
    decimal OnOrderQuantity = 0m
);