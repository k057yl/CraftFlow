namespace CraftFlow.SharedKernel.Dtos.Purchasing;
public record SupplierDto(
    Guid Id,
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    bool IsActive
);