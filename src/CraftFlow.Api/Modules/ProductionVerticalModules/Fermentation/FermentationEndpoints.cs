using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.AddFermentationReading;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.ChangeStage;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.CompleteFermentationBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.CreateFermentationBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.DiscardFermentationBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.GetFermentationBatches;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Fermentation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation;

public sealed record CompleteFermentationBatchRequest(
    decimal ActualOutputQuantity,
    int UnitsCount,
    decimal? OverheadPercentage,
    string? BatchNumber,
    List<decimal>? ItemWeights = null
);

public sealed record DiscardFermentationBatchRequest(
    string Reason
);

public static class FermentationEndpoints
{
    private const string MODULE_TAG = "Fermentation";
    private const string ROUTE_ID_PARAM = "{id:guid}";
    private const string SEGMENT_DISCARD = "discard";

    public static void MapFermentationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapGet(ApiEndpoints.Fermentation.BATCHES, async ([FromQuery] bool includeCompleted, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetFermentationBatchesQuery(includeCompleted), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Fermentation.BATCHES, async ([FromBody] CreateFermentationBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Fermentation.BATCHES}/{ROUTE_ID_PARAM}/{ApiEndpoints.Fermentation.READINGS}", async (
            [FromRoute] Guid id,
            [FromBody] AddFermentationReadingRequest body,
            ISender sender,
            CancellationToken ct) =>
        {
            var command = new AddFermentationReadingCommand(
                id,
                body.Ph,
                body.Temperature,
                body.DegassedOrBurped,
                body.BrineToppedUp,
                body.SensoryNotes);

            return (await sender.Send(command, ct)).ToHttpResult();
        });

        group.MapPost($"{ApiEndpoints.Fermentation.BATCHES}/{ROUTE_ID_PARAM}/{ApiEndpoints.Fermentation.MOVE_TO_COLD}", async (
            [FromRoute] Guid id,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new MoveToColdStorageCommand(id), ct)).ToHttpResult(noContent: true));

        group.MapPost($"{ApiEndpoints.Fermentation.BATCHES}/{ROUTE_ID_PARAM}/{ApiEndpoints.Fermentation.COMPLETE}", async (
            [FromRoute] Guid id,
            [FromBody] CompleteFermentationBatchRequest body,
            ISender sender,
            CancellationToken ct) =>
        {
            var command = new CompleteFermentationBatchCommand(
                id,
                body.ActualOutputQuantity,
                body.UnitsCount,
                body.OverheadPercentage,
                body.BatchNumber,
                body.ItemWeights);

            return (await sender.Send(command, ct)).ToHttpResult(noContent: true);
        });

        group.MapPost($"{ApiEndpoints.Fermentation.BATCHES}/{ROUTE_ID_PARAM}/{SEGMENT_DISCARD}", async (
            [FromRoute] Guid id,
            [FromBody] DiscardFermentationBatchRequest body,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new DiscardFermentationBatchCommand(id, body.Reason), ct)).ToHttpResult(noContent: true));
    }
}