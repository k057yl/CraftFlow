namespace CraftFlow.SharedKernel.Dtos.Traceability;

public sealed record TraceabilityProductionBatchDto(
    Guid ProductionBatchId,
    string BatchName,
    int BatchStatusInt,
    DateTime StartedAt,
    DateTime? CompletedAt,
    decimal PlannedQuantity,
    decimal ActualOutputQuantity,
    decimal OutputYieldPercentage,
    string? EquipmentName,
    string? ResponsibleUserEmail,
    DateTime? LastSanitationAt,
    bool HasSanitationWarning,
    string? DiscardReason,
    List<TraceabilityIngredientDto> ConsumedIngredients,
    List<TraceabilityProductLotDto> OutputProductLots
);