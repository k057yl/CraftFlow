using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.AddMeatReading;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.CompleteMeatBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.CreateMeatBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.DiscardMeatBatch;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetActiveMeatBatchesSummary;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetMeatBatches;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetMeatBatchReadings;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing;

public static class MeatProcessingEndpoints
{
    private const string MODULE_TAG = "MeatProcessing";

    public static void MapMeatProcessingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapGet(ApiEndpoints.MeatProcessing.BATCHES, async (bool? includeClosed, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetMeatBatchesQuery(includeClosed ?? false), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.MeatProcessing.BATCHES_ACTIVE_SUMMARY, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetActiveMeatBatchesSummaryQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.MeatProcessing.BATCHES, async (CreateMeatBatchRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new CreateMeatBatchCommand(request), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.MeatProcessing.BATCH_READINGS, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetMeatBatchReadingsQuery(id), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.MeatProcessing.BATCH_READINGS, async (Guid id, AddMeatReadingRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new AddMeatReadingCommand(id, request), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.MeatProcessing.BATCH_COMPLETE, async (Guid id, CompleteMeatBatchRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new CompleteMeatBatchCommand(id, request), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.MeatProcessing.BATCH_DISCARD, async (Guid id, DiscardMeatBatchRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DiscardMeatBatchCommand(id, request), ct)).ToHttpResult());
    }
}