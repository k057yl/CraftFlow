using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Telegram.Account;
using CraftFlow.Api.Modules.CoreDomainServices.Telegram.GenerateTelegramLink;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Telegram;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Telegram;

public static class TelegramEndpoints
{
    private const string MODULE_TAG = "Telegram";

    public static void MapTelegramEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapGet(ApiEndpoints.Telegram.STATUS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetTelegramStatusQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Telegram.LINK, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GenerateTelegramLinkCommand(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Telegram.UNLINK, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new UnlinkTelegramCommand(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Telegram.TOGGLE_NOTIFICATIONS, async (ToggleTelegramNotificationsRequest req, ISender sender, CancellationToken ct) =>
            (await sender.Send(new ToggleTelegramNotificationsCommand(req.IsEnabled), ct)).ToHttpResult());
    }
}