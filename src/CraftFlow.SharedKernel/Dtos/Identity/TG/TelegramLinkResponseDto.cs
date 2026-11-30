namespace CraftFlow.SharedKernel.Dtos.Identity.TG;

public record TelegramLinkResponseDto(
    string DeepLinkUrl,
    DateTime ExpiresAtUtc
);