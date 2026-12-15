namespace CraftFlow.SharedKernel.Dtos.Sales;

public sealed record LotItemDetailsDto(
    Guid Id,
    string ItemNumber,
    decimal CurrentWeight
);