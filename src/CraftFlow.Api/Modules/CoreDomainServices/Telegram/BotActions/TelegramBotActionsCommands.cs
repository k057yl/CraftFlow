using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Telegram.BotActions;

public sealed record ToggleTelegramMuteCommand(long ChatId, bool Mute, string? FallbackLang) : IRequest<string>;
public sealed record GetTelegramStatusQuery(long ChatId, string? FallbackLang) : IRequest<string>;