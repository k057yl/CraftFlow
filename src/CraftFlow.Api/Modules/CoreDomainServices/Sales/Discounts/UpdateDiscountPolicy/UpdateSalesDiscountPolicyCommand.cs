using CraftFlow.Api.Core.Authorization;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Discounts.UpdateDiscountPolicy;

public sealed record UpdateSalesDiscountPolicyCommand(
    DiscountStackingMode StackingMode,
    decimal MaxTotalDiscountPercentage,
    List<CumulativeDiscountTier> CumulativeTiers
) : IRequest<Result<bool>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SALES_MANAGE;
}