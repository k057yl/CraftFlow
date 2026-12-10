namespace CraftFlow.Api.Modules.CoreDomainServices.Procurement.Suppliers.UpdateSupplier;
public sealed record UpdateSupplierRequest(
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes)
{
    public UpdateSupplierCommand ToCommand(Guid id) =>
        new(id, Name, LegalName, TaxId, Phone, Email, Address, Notes);
}