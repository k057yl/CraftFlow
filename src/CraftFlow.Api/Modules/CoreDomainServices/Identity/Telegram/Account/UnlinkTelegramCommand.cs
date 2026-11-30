using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.Account;

public record UnlinkTelegramCommand : IRequest<Result>;