using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Finance.Costing.EstimateCost;
using CraftFlow.Api.Modules.CoreDomainServices.Finance.Costing.GetBatchCost;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CraftFlow.Api.Modules.CoreDomainServices.Finance;

public record EstimateCostRequest(
    [FromQuery] Guid RecipeId,
    [FromQuery] decimal PlannedQty);

public static class FinanceEndpoints
{
    private const string MODULE_TAG = "Finance";
    private const string ROUTE_ID_SEGMENT = "{id:guid}";

    public static void MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapGet($"{ApiEndpoints.Finance.PRODUCTION_COSTING}/{ROUTE_ID_SEGMENT}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetBatchCostQuery(id), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Finance.ESTIMATE_COST, async ([AsParameters] EstimateCostRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new EstimateCostQuery(request.RecipeId, request.PlannedQty), ct)).ToHttpResult());
    }
}