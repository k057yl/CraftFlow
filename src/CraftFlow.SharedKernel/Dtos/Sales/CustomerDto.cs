namespace CraftFlow.SharedKernel.Dtos.Sales;

public record CustomerDto(
    Guid Id,
    string Name,
    string? ContactPerson = null,
    string? Phone = null,
    string? Email = null,
    string? LegalName = null,
    string? TaxId = null,
    string? DeliveryAddress = null,
    string? Notes = null,
    decimal PersonalDiscountPercentage = 0m,
    decimal TotalSpentAmount = 0m
);