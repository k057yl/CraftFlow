using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.UpdateSupplier;

public record UpdateSupplierCommand(
    Guid Id,
    string Name,
    string? LegalName,
    string? TaxId,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    PaymentTerms? PaymentTerms = null,
    decimal? CreditLimit = null,
    int? MaxOpenInvoices = null,
    BlockMode? BlockMode = null,
    string? BlockReason = null
) : IRequest<Result>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SUPPLIERS_MANAGE;
}