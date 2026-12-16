using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Traceability;

namespace CraftFlow.SharedKernel.Dtos.Traceability;
public record ProductionBatchHistoryItemDto(
    Guid BatchId,
    string BatchNumber,
    AppModule Module,
    string ProductName,
    string RecipeName,
    ProductionBatchOutcome Outcome,
    decimal PlannedQuantity,
    decimal ActualQuantity,
    int UnitsCount,
    DateTime StartedAtUtc,
    DateTime FinishedAtUtc,
    string? DiscardReason,
    string ResponsibleUserDisplay,
    Guid? OutputStockLotId
);