using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Suppliers.CreateSupplier;

public record CreateSupplierCommand(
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
    string? BlockReason = null
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SUPPLIERS_MANAGE;
}