using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.AddCheeseReading;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.CompleteCheeseBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.DeleteDraftBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.DiscardBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.GetActiveBatchesSummary;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.GetBatchesReadyForAging;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.GetCheeseBatchReadings;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.StartDraftBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.StartProductionBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.ConsumeIngredient;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Planning.PlanProductionBatch;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking;

public static class CheeseMakingEndpoints
{
    private const string MODULE_TAG = "Cheese Making";

    public static void MapCheeseMakingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapGet(ApiEndpoints.CheeseMaking.BATCHES_READY_AGING, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetBatchesReadyForAgingQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.BATCHES_START, async (StartCheeseBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.BATCHES_COMPLETE, async (CompleteCheeseBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.BATCHES_CONSUME, async (ConsumeIngredientCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.BATCHES_DISCARD, async (DiscardBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.CheeseMaking.BATCHES_ACTIVE_SUMMARY, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetActiveBatchesSummaryQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.BATCHES_PLAN, async (PlanCheeseBatchCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapDelete(ApiEndpoints.CheeseMaking.BATCH_BY_ID, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteDraftBatchCommand(id), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.BATCH_START_DRAFT, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new StartDraftBatchCommand(id), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.CheeseMaking.BATCH_READINGS, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetCheeseBatchReadingsQuery(id), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.BATCH_READINGS, async (Guid id, AddCheeseReadingCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command with { CheeseBatchId = id }, ct)).ToHttpResult());
    }
}