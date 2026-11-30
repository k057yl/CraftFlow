namespace CraftFlow.SharedKernel.Dtos.Identity.TG;

public record TelegramStatusDto(
    bool IsLinked,
    string? Username,
    DateTime? LinkedAtUtc,
    bool IsNotificationsEnabled
);