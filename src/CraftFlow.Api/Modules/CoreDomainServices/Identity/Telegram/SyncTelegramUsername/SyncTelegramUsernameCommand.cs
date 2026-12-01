using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.SyncTelegramUsername;

public record SyncTelegramUsernameCommand(long ChatId, string? Username, string? LanguageCode) : IRequest<Result>;