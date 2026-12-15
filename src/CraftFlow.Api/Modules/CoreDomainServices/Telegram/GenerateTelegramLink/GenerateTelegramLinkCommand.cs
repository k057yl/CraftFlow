using CraftFlow.SharedKernel.Dtos.Telegram;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Telegram.GenerateTelegramLink;

public record GenerateTelegramLinkCommand : IRequest<Result<TelegramLinkResponseDto>>;