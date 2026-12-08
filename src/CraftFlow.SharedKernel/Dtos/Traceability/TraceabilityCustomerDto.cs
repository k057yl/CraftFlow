namespace CraftFlow.SharedKernel.Dtos.Traceability;

public sealed record TraceabilityCustomerDto(
    Guid CustomerId,
    string CustomerName,
    Guid SalesOrderId,
    decimal QuantityShipped
);