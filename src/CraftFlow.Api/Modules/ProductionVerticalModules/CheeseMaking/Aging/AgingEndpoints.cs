using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.AddAgingReading;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.DiscardAgingLot;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.DiscardSpecificAgingItems;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.GetActiveAgingLots;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.GetAgingLotDetails;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.GetAgingLotItems;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.GetAgingLotReadings;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.ReleaseFromAging;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.TransferToAging;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Chambers.CreateChamber;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Chambers.DeleteChamber;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Chambers.GetAgingChambers;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging;

public sealed record AddAgingReadingRequest(
    decimal? Temperature,
    decimal? HumidityPercentage,
    decimal? SampleWeightKg,
    bool Flipped,
    bool WashedOrBrushed,
    string? SensoryNotes
);

public static class AgingEndpoints
{
    private const string MODULE_TAG = "Aging";
    private const string ROUTE_ID_PARAM = "{id:guid}";
    private const string SEGMENT_DISCARD = "discard";
    private const string SEGMENT_ITEMS = "items";
    private const string SEGMENT_READINGS = "readings";

    public static void MapAgingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        // --- COMMANDS ---
        group.MapPost(ApiEndpoints.CheeseMaking.AGING_LOTS_TRANSFER, async (TransferToAgingCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.AGING_LOTS_RELEASE, async (ReleaseFromAgingCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{SEGMENT_DISCARD}", async (DiscardAgingLotCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.AGING_LOTS_DISCARD_ITEMS, async (DiscardSpecificAgingItemsCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{ROUTE_ID_PARAM}/{SEGMENT_READINGS}",
            async (Guid id, AddAgingReadingRequest request, ISender sender, CancellationToken ct) =>
            {
                var command = new AddAgingReadingCommand(
                    id,
                    request.Temperature,
                    request.HumidityPercentage,
                    request.SampleWeightKg,
                    request.Flipped,
                    request.WashedOrBrushed,
                    request.SensoryNotes);

                return (await sender.Send(command, ct)).ToHttpResult();
            });

        // --- AGING CHAMBERS ---
        group.MapGet(ApiEndpoints.CheeseMaking.AGING_CHAMBERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetAgingChambersQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.CheeseMaking.AGING_CHAMBERS, async (CreateChamberCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapDelete($"{ApiEndpoints.CheeseMaking.AGING_CHAMBERS}/{ROUTE_ID_PARAM}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteChamberCommand(id), ct)).ToHttpResult());

        // --- AGING LOTS (QUERIES VIA MEDIATR) ---
        group.MapGet(ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetActiveAgingLotsQuery(), ct)).ToHttpResult());

        group.MapGet($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{ROUTE_ID_PARAM}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetAgingLotDetailsQuery(id), ct)).ToHttpResult(notFoundOnError: true));

        group.MapGet($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{ROUTE_ID_PARAM}/{SEGMENT_ITEMS}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetAgingLotItemsQuery(id), ct)).ToHttpResult(notFoundOnError: true));

        group.MapGet($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{ROUTE_ID_PARAM}/{SEGMENT_READINGS}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetAgingLotReadingsQuery(id), ct)).ToHttpResult());
    }
}