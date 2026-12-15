namespace CraftFlow.SharedKernel.Dtos.Telegram;

public record TelegramStatusDto(
    bool IsLinked,
    string? Username,
    DateTime? LinkedAtUtc,
    bool IsNotificationsEnabled
);