using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Modules.CoreDomainServices.Traceability.GetBackwardTraceability;
using CraftFlow.Api.Modules.CoreDomainServices.Traceability.GetForwardTraceability;
using CraftFlow.Api.Modules.CoreDomainServices.Traceability.GetProductionBatchHistory;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Traceability;

public static class TraceabilityEndpoints
{
    private const string MODULE_TAG = "Traceability";

    public static void MapTraceabilityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapGet(ApiEndpoints.Traceability.FORWARD_LOTS, async (TraceabilityRead.TraceabilityReadService readService, ITenantContext tenantContext) =>
            Results.Ok(await readService.GetRawMaterialLotsHistoryAsync(tenantContext.TenantId)));

        group.MapGet(ApiEndpoints.Traceability.BACKWARD_LOTS, async (TraceabilityRead.TraceabilityReadService readService, ITenantContext tenantContext) =>
            Results.Ok(await readService.GetProductLotsHistoryAsync(tenantContext.TenantId)));

        group.MapGet(ApiEndpoints.Traceability.FORWARD_BY_LOT, async (Guid stockLotId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetForwardTraceabilityQuery(stockLotId), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Traceability.BACKWARD_BY_LOT, async (Guid productStockLotId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetBackwardTraceabilityQuery(productStockLotId), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Traceability.BATCH_HISTORY, async (
            [AsParameters] GetProductionBatchHistoryQuery query,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(query, ct)).ToHttpResult());
    }
}