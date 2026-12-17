using CraftFlow.SharedKernel.Enums.MeatProcessing;

namespace CraftFlow.SharedKernel.Dtos.MeatProcessing;

public sealed record MeatBatchDto(
    Guid Id,
    Guid RecipeId,
    Guid TargetProductId,
    Guid WarehouseId,
    Guid DestinationWarehouseId,
    Guid EquipmentLocationId,
    Guid? ResponsibleUserId,
    string BatchNumber,
    string RecipeName,
    decimal RawMeatWeightKg,
    decimal? CurrentWeightKg,
    decimal? ShrinkagePercentage,
    string ChamberOrHookInfo,
    decimal ActualOutputQuantity,
    int UnitsCount,
    decimal? OverheadPercentage,
    string? DiscardReason,
    MeatBatchStage Stage,
    int TargetDurationMinutes,
    DateTime StartedAt,
    DateTime? StageChangedAt,
    DateTime? CompletedAt,
    DateTime? DiscardedAt,
    IReadOnlyList<MeatReadingDto> Readings);