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
    TraceabilityProductionBatchDto? OriginBatch
);