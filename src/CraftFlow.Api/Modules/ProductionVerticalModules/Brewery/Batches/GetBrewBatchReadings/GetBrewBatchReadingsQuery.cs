using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.GetBrewBatchReadings;

public record GetBrewBatchReadingsQuery(Guid BrewBatchId) : IRequest<Result<List<BrewReadingDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_VIEW;
}