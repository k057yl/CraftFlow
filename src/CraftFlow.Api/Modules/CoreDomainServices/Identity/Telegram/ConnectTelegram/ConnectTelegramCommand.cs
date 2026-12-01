using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.ConnectTelegram;

public record ConnectTelegramCommand(long ChatId, string? Username, string? LanguageCode, string Token) : IRequest<Result<bool>>;