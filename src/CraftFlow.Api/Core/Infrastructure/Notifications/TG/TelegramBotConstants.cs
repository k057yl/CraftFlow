namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public static class TelegramBotConstants
{
    public const string CMD_START = "/start";
    public const string CMD_STATUS = "/status";
    public const string CMD_STOP = "/stop";
    public const string CMD_MUTE = "/mute";

    public const int SHORT_BATCH_MAX_MINUTES = 30;
    public const int LONG_BATCH_MIN_MINUTES = 2880; // 48 часов

    public const int PRE_WARN_SHORT_MINUTES = 5;
    public const int PRE_WARN_MEDIUM_MINUTES = 15;
    public const int PRE_WARN_LONG_FINAL_MINUTES = 30;
    public const int PRE_WARN_LONG_DAY_MINUTES = 1440; // 24 часа

    public const int OVERDUE_REMINDER_MINUTES = 15;
    public const int OVERDUE_ESCALATION_MINUTES = 60;
}