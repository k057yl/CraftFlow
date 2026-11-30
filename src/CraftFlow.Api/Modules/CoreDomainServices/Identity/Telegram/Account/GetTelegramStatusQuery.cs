using CraftFlow.SharedKernel.Dtos.Identity.TG;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.Account;

public record GetTelegramStatusQuery : IRequest<Result<TelegramStatusDto>>;