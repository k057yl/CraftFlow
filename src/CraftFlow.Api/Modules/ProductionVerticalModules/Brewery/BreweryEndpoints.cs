using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.AddBrewReading;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.CompleteBrewBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.CreateBrewBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.DiscardBrewBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.GetBrewBatches;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.MoveBrewToConditioning;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery;

public static class BreweryEndpoints
{
    private const string MODULE_TAG = "Brewery";

    public static void MapBreweryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapPost(ApiEndpoints.Brewery.BATCHES, async (CreateBrewBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.BATCH_READINGS, async (Guid id, AddBrewReadingCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command with { BrewBatchId = id }, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.BATCH_MOVE_TO_CONDITIONING, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new MoveBrewToConditioningCommand(id), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.BATCH_COMPLETE, async (Guid id, CompleteBrewBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command with { BrewBatchId = id }, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.BATCH_DISCARD, async (Guid id, DiscardBrewBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command with { BrewBatchId = id }, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Brewery.BATCHES, async (bool? includeCompleted, ISender sender, CancellationToken ct) =>
    (       await sender.Send(new GetBrewBatchesQuery(includeCompleted ?? false), ct)).ToHttpResult());
    }
}