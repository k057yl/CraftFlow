namespace CraftFlow.SharedKernel.Dtos.Telegram;
public record TelegramLinkResponseDto(
    string DeepLinkUrl,
    DateTime ExpiresAtUtc
);

public record TelegramStatusDto(
    bool IsLinked,
    string? Username,
    DateTime? LinkedAtUtc,
    bool IsNotificationsEnabled
);

public record ToggleTelegramNotificationsRequest(bool IsEnabled);