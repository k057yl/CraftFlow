using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Sales;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.UpdateCustomer;

public record UpdateCustomerCommand(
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
    CustomerTier? Tier = null,
    SalesChannel? Channel = null,
    PaymentTerms? PaymentTerms = null
) : IRequest<Result<bool>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.CUSTOMERS_MANAGE;
}