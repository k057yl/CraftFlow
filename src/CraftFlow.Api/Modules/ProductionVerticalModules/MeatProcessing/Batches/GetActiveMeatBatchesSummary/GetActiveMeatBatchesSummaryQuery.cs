using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetActiveMeatBatchesSummary;

public sealed record GetActiveMeatBatchesSummaryQuery : IRequest<Result<IEnumerable<ActiveMeatBatchSummaryDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_VIEW;
}