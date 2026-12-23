using CraftFlow.SharedKernel.Enums.MeatProcessing;

namespace CraftFlow.SharedKernel.Dtos.MeatProcessing;
public sealed record AddMeatReadingRequest(
    decimal? CurrentWeightKg,
    decimal? Temperature,
    decimal? HumidityPercentage,
    bool TurnedOrSmoked,
    string? SensoryNotes);

public sealed record AdvanceMeatStageRequest(
    MeatBatchStage NextStage);

public sealed record CompleteMeatBatchRequest(
    decimal ActualOutputQuantity,
    int UnitsCount,
    decimal? OverheadPercentage,
    string? BatchNumber,
    List<decimal>? ItemWeights = null,
    decimal? UnitPrice = null,
    bool RequiresAging = false,
    Guid? MeatAgingChamberId = null,
    int? MinAgingDays = null,
    Guid? StorageLocationId = null,
    DateTime? ExpirationDate = null);

public sealed record CreateMeatBatchRequest(
    Guid RecipeId,
    Guid WarehouseId,
    Guid DestinationWarehouseId,
    Guid EquipmentLocationId,
    string BatchNumber,
    decimal RawMeatWeightKg,
    string ChamberOrHookInfo,
    Guid? ResponsibleUserId);

public sealed record DiscardMeatBatchRequest(string Reason);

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

public sealed record MeatReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? CurrentWeightKg,
    decimal? Temperature,
    decimal? HumidityPercentage,
    bool TurnedOrSmoked,
    string? SensoryNotes);

public sealed record ActiveMeatBatchSummaryDto(
    Guid Id,
    string BatchNumber,
    string RecipeName,
    decimal RawMeatWeightKg,
    decimal? CurrentWeightKg,
    decimal? ShrinkagePercentage,
    string ChamberOrHookInfo,
    MeatBatchStage Stage,
    DateTime StartedAt,
    int TargetDurationMinutes,
    int ElapsedMinutes,
    int DaysElapsed,
    bool IsOverdue
);