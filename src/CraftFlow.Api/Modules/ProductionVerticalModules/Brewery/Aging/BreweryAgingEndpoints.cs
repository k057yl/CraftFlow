using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.AddBrewAgingReading;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.CreateBrewAgingChamber;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.DiscardBrewAgingItems;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.DiscardBrewAgingLot;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.GetBrewAgingChambers;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.GetBrewAgingLots;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.ReleaseBrewAgingLot;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.TransferBrewBatchToAging;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging;

public static class BreweryAgingEndpoints
{
    private const string MODULE_TAG = "Brewery Aging";

    public static void MapBreweryAgingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapGet(ApiEndpoints.Brewery.AGING_CHAMBERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetBrewAgingChambersQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.AGING_CHAMBERS, async (CreateBrewAgingChamberRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new CreateBrewAgingChamberCommand(request), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Brewery.AGING_LOTS, async (bool? includeClosed, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetBrewAgingLotsQuery(includeClosed ?? false), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.BATCH_TRANSFER_TO_AGING, async (Guid id, TransferBrewBatchToAgingRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new TransferBrewBatchToAgingCommand(id, request), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.AGING_LOT_RELEASE, async (Guid id, ReleaseBrewAgingLotRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new ReleaseBrewAgingLotCommand(id, request), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.AGING_LOT_DISCARD, async (Guid id, DiscardBrewAgingLotRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DiscardBrewAgingLotCommand(id, request), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.AGING_LOT_DISCARD_ITEMS, async (Guid id, DiscardBrewAgingItemsRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DiscardBrewAgingItemsCommand(id, request), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Brewery.AGING_LOT_READINGS, async (Guid id, AddBrewAgingReadingRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new AddBrewAgingReadingCommand(id, request), ct)).ToHttpResult());
    }
}