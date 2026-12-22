using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.DiscardBrewAgingItems;

public sealed record DiscardBrewAgingItemsCommand(
    Guid LotId,
    DiscardBrewAgingItemsRequest Request
) : IRequest<Result>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
}