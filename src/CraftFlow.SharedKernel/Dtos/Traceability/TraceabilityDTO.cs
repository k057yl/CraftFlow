using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Traceability;

namespace CraftFlow.SharedKernel.Dtos.Traceability;

public sealed record BackwardTraceabilityDto(
    Guid? SalesOrderId,
    Guid? CustomerId,
    string CustomerName,
    List<TraceabilityCustomerDto> Customers,
    Guid ProductStockLotId,
    string ProductBatchNumber,
    string ProductName,
    decimal CurrentStockQuantity,
    string UnitOfMeasure,
    int AgingDaysTotal,
    decimal AgingLossPercentage,
    string StorageChamberName,
    DateTime? ChamberLastSanitationAt,
    TraceabilityProductionBatchDto? OriginBatch,
    decimal InitialQuantity = 0m,
    int UnitsCount = 0,
    string WarehouseName = "",
    DateTime? CreatedDate = null,
    DateTime? ExpirationDate = null
);

public sealed record ForwardTraceabilityDto(
    Guid RawMaterialStockLotId,
    string RawMaterialBatchNumber,
    string RawMaterialName,
    List<TraceabilityProductionBatchDto> Batches,
    decimal InitialQuantity = 0m,
    decimal CurrentStockQuantity = 0m,
    string UnitOfMeasure = "",
    Guid? SupplierId = null,
    string SupplierName = "",
    string WarehouseName = "",
    DateTime? ReceivedDate = null,
    DateTime? ExpirationDate = null,
    bool IsSemiFinished = false
);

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

public sealed record TraceabilityAgingLotDto(
    Guid AgingLotId,
    string AgingBatchNumber,
    string ChamberName,
    string AgingStatus
);

public sealed record TraceabilityCustomerDto(
    Guid CustomerId,
    string CustomerName,
    Guid SalesOrderId,
    decimal QuantityShipped
);

public sealed record TraceabilityIngredientDto(
    Guid RawMaterialStockLotId,
    string RawMaterialName,
    string BatchNumber,
    decimal QuantityUsed,
    string UnitOfMeasure,
    Guid? SupplierId,
    string SupplierName
);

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

public sealed record TraceabilityProductLotDto(
    Guid ProductStockLotId,
    string ProductName,
    string BatchNumber,
    decimal CurrentStockQuantity,
    string UnitOfMeasure,
    int AgingDaysTotal,
    decimal AgingLossPercentage,
    string StorageChamberName,
    List<TraceabilityCustomerDto> Customers
);