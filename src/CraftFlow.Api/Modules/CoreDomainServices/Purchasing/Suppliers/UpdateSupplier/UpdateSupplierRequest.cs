using CraftFlow.SharedKernel.Enums.Common;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.UpdateSupplier;

public sealed record UpdateSupplierRequest(
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    PaymentTerms PaymentTerms = PaymentTerms.ON_DELIVERY,
    decimal CreditLimit = 0m,
    int MaxOpenInvoices = 0,
    BlockMode BlockMode = BlockMode.NONE,
    string? BlockReason = null)
{
    public UpdateSupplierCommand ToCommand(Guid id) =>
        new(id, Name, LegalName, TaxId, Phone, Email, Address, Notes, PaymentTerms, CreditLimit, MaxOpenInvoices, BlockMode, BlockReason);
}