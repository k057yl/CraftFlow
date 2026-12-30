using CraftFlow.SharedKernel.Enums.Common;

namespace CraftFlow.Wpf.Models.WarehouseAndSuppliers;

public class SupplierGridDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string? TaxId { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; }

    public PaymentTerms PaymentTerms { get; set; } = PaymentTerms.ON_DELIVERY;
    public decimal DebtAmount { get; set; }
    public decimal CreditLimit { get; set; }
    public int OpenInvoicesCount { get; set; }
    public int MaxOpenInvoices { get; set; }
    public BlockMode BlockMode { get; set; } = BlockMode.NONE;
    public string? BlockReason { get; set; }
}