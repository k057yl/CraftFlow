using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.BotActions;

public sealed record ToggleTelegramMuteCommand(long ChatId, bool Mute, string? FallbackLang) : IRequest<string>;
public sealed record GetTelegramStatusQuery(long ChatId, string? FallbackLang) : IRequest<string>;
public sealed record CompleteBatchFromTelegramCommand(long ChatId, Guid BatchId, string? FallbackLang) : IRequest<string>;
public sealed record ExtendBatchFromTelegramCommand(long ChatId, Guid BatchId, int AdditionalMinutes, string? FallbackLang) : IRequest<string>;
public sealed record CompleteFermentationFromTelegramCommand(long ChatId, Guid BatchId, string? FallbackLang) : IRequest<string>;
public sealed record MoveFermentationToColdFromTelegramCommand(long ChatId, Guid BatchId, string? FallbackLang) : IRequest<string>;
public sealed record ExtendFermentationFromTelegramCommand(long ChatId, Guid BatchId, int AdditionalMinutes, string? FallbackLang) : IRequest<string>;