using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.DiscardMeatAgingItems;

public sealed record DiscardMeatAgingItemsCommand(
    Guid LotId,
    DiscardMeatAgingItemsRequest Request
) : IRequest<Result>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
}