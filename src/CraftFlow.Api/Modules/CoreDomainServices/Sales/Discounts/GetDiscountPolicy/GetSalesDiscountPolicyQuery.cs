using CraftFlow.Api.Core.Authorization;
using CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Discounts.GetDiscountPolicy;

public sealed record GetSalesDiscountPolicyQuery : IRequest<Result<SalesDiscountPolicy>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SALES_VIEW;
}