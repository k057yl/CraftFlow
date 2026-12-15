using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateBatchRequirements;
using CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateMaxOutput;
using CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateMrpRequirements;
using CraftFlow.Api.Modules.CoreDomainServices.MRP.CreateProcurement;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CraftFlow.Api.Modules.CoreDomainServices.MRP;

public record CalculateBatchRequirementsRequest(
    [FromQuery] Guid RecipeId,
    [FromQuery] Guid WarehouseId,
    [FromQuery] decimal PlannedQty);

public static class MrpEndpoints
{
    private const string MODULE_TAG = "MRP";

    public static void MapMrpEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapPost(ApiEndpoints.Mrp.REQUIREMENTS, async (CalculateMrpRequirementsQuery query, ISender sender, CancellationToken ct) =>
            (await sender.Send(query, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Mrp.CREATE_PURCHASE_ORDER, async (CreateProcurementFromMrpCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Mrp.CALCULATE_BATCH_REQUIREMENTS, async ([AsParameters] CalculateBatchRequirementsRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new CalculateBatchRequirementsQuery(request.RecipeId, request.WarehouseId, request.PlannedQty), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Mrp.CALCULATE_MAX_OUTPUT, async (Guid recipeId, Guid warehouseId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new CalculateMaxOutputQuery(recipeId, warehouseId), ct)).ToHttpResult());
    }
}