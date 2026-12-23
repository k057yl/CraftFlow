using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetMeatBatchReadings;

public sealed record GetMeatBatchReadingsQuery(Guid MeatBatchId) : IRequest<Result<List<MeatReadingDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_VIEW;
}