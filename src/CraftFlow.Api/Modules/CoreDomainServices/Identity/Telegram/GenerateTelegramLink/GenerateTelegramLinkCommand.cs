using CraftFlow.SharedKernel.Dtos.Identity.TG;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.GenerateTelegramLink;

public record GenerateTelegramLinkCommand : IRequest<Result<TelegramLinkResponseDto>>;