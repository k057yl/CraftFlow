namespace CraftFlow.SharedKernel.Dtos.Traceability;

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