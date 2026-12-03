using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Promos.CreateSalesPromo;

public sealed record CreateSalesPromoCommand(
    string Name,
    decimal DiscountPercentage,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    Guid? ProductId = null
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SALES_MANAGE;
}