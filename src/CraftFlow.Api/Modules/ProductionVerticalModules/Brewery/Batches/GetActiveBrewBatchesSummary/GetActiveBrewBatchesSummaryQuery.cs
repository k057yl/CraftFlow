using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.GetActiveBrewBatchesSummary;

public record GetActiveBrewBatchesSummaryQuery : IRequest<Result<IEnumerable<ActiveBrewBatchSummaryDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_VIEW;
}