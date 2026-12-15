namespace CraftFlow.SharedKernel.Dtos.Purchasing;

public record UpdateSupplierRequest(
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes
);