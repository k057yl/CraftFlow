using CraftFlow.SharedKernel.Dtos.Telegram;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Telegram.Account;

public record GetTelegramStatusQuery : IRequest<Result<TelegramStatusDto>>;