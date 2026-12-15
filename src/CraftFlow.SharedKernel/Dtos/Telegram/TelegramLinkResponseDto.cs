namespace CraftFlow.SharedKernel.Dtos.Telegram;

public record TelegramLinkResponseDto(
    string DeepLinkUrl,
    DateTime ExpiresAtUtc
);