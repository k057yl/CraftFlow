namespace CraftFlow.SharedKernel.Dtos.CheeseMaking;

public sealed record ActiveBatchSummaryDto(
    Guid Id,
    string BatchName,
    string RecipeName,
    decimal PlannedOutputQuantity,
    DateTime? StartedAt,
    DateTime? ScheduledAt,
    int TargetDurationMinutes,
    int ElapsedMinutes,
    bool IsOverdue,
    string State
);

public record BatchCostDto(
    Guid BatchId,
    string RecipeName,
    decimal PlannedOutputQuantity,
    decimal ActualOutputQuantity,
    decimal TotalRawMaterialCost,
    decimal TotalCostWithOverhead,
    decimal? OverheadPercentage,
    decimal UnitCost
);

public record BatchReadyForAgingDto(
    Guid Id,
    string Name,
    int DefaultAgingDays,
    int UnitsCount = 1
);

public record RequirementCalculationDto(
    string MaterialName,
    decimal RequiredQty,
    decimal AvailableQty,
    bool IsSufficient
);

public record RequirementItemDto(
    string MaterialName,
    decimal RequiredQty,
    decimal AvailableQty,
    bool IsSufficient
);

public record CheeseReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? Temperature,
    decimal? Ph,
    decimal? AcidityTurner,
    bool RennetAddedOrCurdCut,
    string? SensoryNotes
);