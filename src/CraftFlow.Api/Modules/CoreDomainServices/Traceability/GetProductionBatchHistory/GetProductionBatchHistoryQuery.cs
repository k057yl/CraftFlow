using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Traceability;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Traceability;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Traceability.GetProductionBatchHistory;

public record GetProductionBatchHistoryQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    AppModule? Module = null,
    ProductionBatchOutcome? Outcome = null
) : IRequest<Result<List<ProductionBatchHistoryItemDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_VIEW;
}