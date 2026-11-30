using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.Account;

public record ToggleTelegramNotificationsCommand(bool IsEnabled) : IRequest<Result>;