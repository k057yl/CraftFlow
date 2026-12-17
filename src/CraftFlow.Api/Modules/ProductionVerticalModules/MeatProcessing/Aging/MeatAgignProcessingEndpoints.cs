using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.AddMeatAgingReading;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.CreateMeatAgingChamber;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.DiscardMeatAgingLot;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.GetMeatAgingChambers;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.GetMeatAgingLots;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.ReleaseMeatAgingLot;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.TransferMeatBatchToAging;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging;

public static class MeatAgingProcessingEndpoints
{
    private const string MODULE_TAG = "MeatAging";

    private const string BATCH_TRANSFER_TO_AGING = ApiEndpoints.MeatProcessing.BATCHES + "/{id:guid}/transfer-to-aging";
    private const string AGING_CHAMBERS = "/api/meat-processing/aging/chambers";
    private const string AGING_LOTS = "/api/meat-processing/aging/lots";
    private const string AGING_LOT_READINGS = AGING_LOTS + "/{id:guid}/readings";
    private const string AGING_LOT_RELEASE = AGING_LOTS + "/{id:guid}/release";
    private const string AGING_LOT_DISCARD = AGING_LOTS + "/{id:guid}/discard";

    public static void MapMeatAgingProcessingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapPost(BATCH_TRANSFER_TO_AGING, async (Guid id, TransferMeatBatchToAgingRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new TransferMeatBatchToAgingCommand(id, request), ct)).ToHttpResult());

        group.MapPost(AGING_CHAMBERS, async (CreateMeatAgingChamberRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new CreateMeatAgingChamberCommand(request), ct)).ToHttpResult());

        group.MapGet(AGING_CHAMBERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetMeatAgingChambersQuery(), ct)).ToHttpResult());

        group.MapGet(AGING_LOTS, async (bool? includeClosed, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetMeatAgingLotsQuery(includeClosed ?? false), ct)).ToHttpResult());

        group.MapPost(AGING_LOT_READINGS, async (Guid id, AddMeatAgingReadingRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new AddMeatAgingReadingCommand(id, request), ct)).ToHttpResult());

        group.MapPost(AGING_LOT_RELEASE, async (Guid id, ReleaseMeatAgingLotRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new ReleaseMeatAgingLotCommand(id, request), ct)).ToHttpResult());

        group.MapPost(AGING_LOT_DISCARD, async (Guid id, DiscardMeatAgingLotRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DiscardMeatAgingLotCommand(id, request), ct)).ToHttpResult());
    }
}