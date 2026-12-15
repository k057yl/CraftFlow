using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Telegram.Account;

public record ToggleTelegramNotificationsCommand(bool IsEnabled) : IRequest<Result>;