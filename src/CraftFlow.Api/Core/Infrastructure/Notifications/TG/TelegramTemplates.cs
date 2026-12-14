using System.Net;

namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public static class TelegramTemplates
{
    private const string CULTURE_UK = "uk";
    private const string CULTURE_EN = "en";
    private const string CULTURE_RU = "ru";

    public static string GetWelcomeWithoutToken(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "Для прив'язки акаунту перейдіть за посиланням із налаштувань профілю в CraftFlow.",
        CULTURE_EN => "To link your account, please follow the link from your profile settings in CraftFlow.",
        _ => "Для привязки аккаунта перейдите по ссылке из настроек профиля в CraftFlow."
    };

    public static string GetLinkSuccess(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "✅ Акаунт CraftFlow успішно прив'язано. Сповіщення надходитимуть сюди.\n\nКоманди:\n/status — активні партії\n/mute — вимкнути сповіщення\n/start — увімкнути знову",
        CULTURE_EN => "✅ Your CraftFlow account has been linked. Notifications will be sent here.\n\nCommands:\n/status — active batches\n/mute — pause notifications\n/start — resume notifications",
        _ => "✅ Аккаунт CraftFlow успешно привязан. Уведомления будут приходить сюда.\n\nКоманды:\n/status — активные партии\n/mute — отключить уведомления\n/start — включить снова"
    };

    public static string GetLinkError(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "❌ Посилання недійсне або застаріле. Згенеруйте нове у застосунку.",
        CULTURE_EN => "❌ The link is invalid or expired. Please generate a new one in the app.",
        _ => "❌ Ссылка недействительна или устарела. Сгенерируйте новую в приложении."
    };

    public static string GetNotificationsMuted(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "🔕 Сповіщення призупинено. Щоб увімкнути знову, надішліть /start.",
        CULTURE_EN => "🔕 Notifications paused. Send /start to re-enable them.",
        _ => "🔕 Уведомления приостановлены. Чтобы включить снова, отправьте /start."
    };

    public static string GetNotificationsUnmuted(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "🔔 Сповіщення знову увімкнено.",
        CULTURE_EN => "🔔 Notifications re-enabled.",
        _ => "🔔 Уведомления снова включены."
    };

    public static string GetUnlinkedUser(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "⚠️ Акаунт не прив'язано. Відкрийте профіль у CraftFlow та перейдіть за посиланням.",
        CULTURE_EN => "⚠️ Account is not linked. Open your profile in CraftFlow and follow the link.",
        _ => "⚠️ Аккаунт не привязан. Откройте профиль в CraftFlow и перейдите по ссылке."
    };

    public static string GetCheeseBatchStarted(string batchName, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"🧀 <b>Варку запущено</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Планова тривалість:</b> {durationFormatted}",
            CULTURE_EN => $"🧀 <b>Batch Started</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Target duration:</b> {durationFormatted}",
            _ => $"🧀 <b>Варка запущена</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Плановая длительность:</b> {durationFormatted}"
        };
    }

    public static string GetCheeseBatchPreCompletionWarning(string batchName, int minutesLeft, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        var leftFormatted = FormatMinutes(minutesLeft, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"⏰ <b>Нагадування: етап скоро завершиться</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Залишилось:</b> ~{leftFormatted}",
            CULTURE_EN => $"⏰ <b>Reminder: Stage finishing soon</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Remaining:</b> ~{leftFormatted}",
            _ => $"⏰ <b>Напоминание: этап скоро завершится</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Осталось:</b> ~{leftFormatted}"
        };
    }

    public static string GetCheeseBatchCompleted(string batchName, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"⏳ <b>Час етапу вийшов!</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Час у роботі:</b> {durationFormatted}\nПідтвердьте завершення або додайте час:",
            CULTURE_EN => $"⏳ <b>Stage timer finished!</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Duration:</b> {durationFormatted}\nComplete the stage or extend the timer:",
            _ => $"⏳ <b>Время этапа вышло!</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Время в работе:</b> {durationFormatted}\nПодтвердите завершение или добавьте время:"
        };
    }

    public static string GetCheeseBatchOverdueReminder(string batchName, int overdueMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        var overdueFormatted = FormatMinutes(overdueMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"🚨 <b>Забута партія!</b>\n\n<b>Партія:</b> <code>{safeName}</code> прострочена вже на <b>{overdueFormatted}</b> і досі в статусі «В роботі».",
            CULTURE_EN => $"🚨 <b>Overdue batch!</b>\n\n<b>Batch:</b> <code>{safeName}</code> is overdue by <b>{overdueFormatted}</b> and still in progress.",
            _ => $"🚨 <b>Забытая партия!</b>\n\n<b>Партия:</b> <code>{safeName}</code> просрочена уже на <b>{overdueFormatted}</b> и всё ещё в статусе «В работе»."
        };
    }

    public static string GetAdminOverdueEscalation(string batchName, int overdueMinutes, string responsibleName)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        var safeUser = WebUtility.HtmlEncode(responsibleName);
        return $"🔥 <b>Эскалация просрочки в цеху</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Просрочка:</b> {overdueMinutes} мин.\n<b>Ответственный:</b> {safeUser}";
    }

    public static IReadOnlyList<NotificationButton> GetBatchActionButtons(Guid batchId, string? languageCode)
    {
        var completeLabel = NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => "✅ Завершити етап",
            CULTURE_EN => "✅ Complete stage",
            _ => "✅ Завершить этап"
        };

        var minSuffix = NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => "хв",
            CULTURE_EN => "m",
            _ => "мин"
        };

        return
        [
            new NotificationButton(completeLabel, $"{TelegramBotConstants.CB_ACTION_CHEESE_COMPLETE}{TelegramBotConstants.CB_DELIMITER}{batchId:N}"),
            new NotificationButton($"⏳ +{TelegramBotConstants.SNOOZE_5_MIN} {minSuffix}", $"{TelegramBotConstants.CB_ACTION_CHEESE_EXTEND}{TelegramBotConstants.CB_DELIMITER}{batchId:N}{TelegramBotConstants.CB_DELIMITER}{TelegramBotConstants.SNOOZE_5_MIN}"),
            new NotificationButton($"⏳ +{TelegramBotConstants.SNOOZE_10_MIN} {minSuffix}", $"{TelegramBotConstants.CB_ACTION_CHEESE_EXTEND}{TelegramBotConstants.CB_DELIMITER}{batchId:N}{TelegramBotConstants.CB_DELIMITER}{TelegramBotConstants.SNOOZE_10_MIN}"),
            new NotificationButton($"⏳ +{TelegramBotConstants.SNOOZE_30_MIN} {minSuffix}", $"{TelegramBotConstants.CB_ACTION_CHEESE_EXTEND}{TelegramBotConstants.CB_DELIMITER}{batchId:N}{TelegramBotConstants.CB_DELIMITER}{TelegramBotConstants.SNOOZE_30_MIN}")
        ];
    }

    public static string GetCallbackBatchCompleted(string batchName, decimal quantity, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"✅ Партію <code>{safeName}</code> завершено (плановий вихід: {quantity:0.##}).",
            CULTURE_EN => $"✅ Batch <code>{safeName}</code> completed (planned output: {quantity:0.##}).",
            _ => $"✅ Партия <code>{safeName}</code> завершена (плановый выход: {quantity:0.##})."
        };
    }

    public static string GetCallbackBatchExtended(string batchName, int addedMinutes, DateTime newEndUtc, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"⏳ До партії <code>{safeName}</code> додано <b>+{addedMinutes} хв</b>. Новий фініш: {newEndUtc:HH:mm} UTC.",
            CULTURE_EN => $"⏳ Extended batch <code>{safeName}</code> by <b>+{addedMinutes} min</b>. New end: {newEndUtc:HH:mm} UTC.",
            _ => $"⏳ К партии <code>{safeName}</code> добавлено <b>+{addedMinutes} мин</b>. Новый финиш: {newEndUtc:HH:mm} UTC."
        };
    }

    public static string GetCallbackBatchNotAvailable(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "⚠️ Партію вже завершено або не знайдено.",
        CULTURE_EN => "⚠️ Batch is already completed or not found.",
        _ => "⚠️ Партия уже завершена или не найдена."
    };

    public static string GetFermentationBatchStarted(string batchNumber, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"🫙 <b>Ферментацію запущено</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Планова тривалість:</b> {durationFormatted}",
            CULTURE_EN => $"🫙 <b>Fermentation Started</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Target duration:</b> {durationFormatted}",
            _ => $"🫙 <b>Ферментация запущена</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Плановая длительность:</b> {durationFormatted}"
        };
    }

    public static string GetFermentationCompleted(string batchNumber, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"⏳ <b>Час ферментації вийшов!</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Час у роботі:</b> {durationFormatted}\nОберіть дію:",
            CULTURE_EN => $"⏳ <b>Fermentation timer finished!</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Duration:</b> {durationFormatted}\nChoose an action:",
            _ => $"⏳ <b>Время ферментации вышло!</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Время в работе:</b> {durationFormatted}\nВыберите действие:"
        };
    }

    public static IReadOnlyList<NotificationButton> GetFermentationActionButtons(Guid batchId, bool canMoveToCold, string? languageCode)
    {
        var culture = NormalizeCulture(languageCode);

        var completeLabel = culture switch
        {
            CULTURE_UK => "✅ Завершити",
            CULTURE_EN => "✅ Complete",
            _ => "✅ Завершить"
        };

        var coldLabel = culture switch
        {
            CULTURE_UK => "❄️ В холод",
            CULTURE_EN => "❄️ To cold",
            _ => "❄️ В холод"
        };

        var hourSuffix = culture switch
        {
            CULTURE_UK => "год",
            CULTURE_EN => "h",
            _ => "ч"
        };

        var buttons = new List<NotificationButton>
        {
            new(completeLabel, $"{TelegramBotConstants.CB_ACTION_FERM_COMPLETE}{TelegramBotConstants.CB_DELIMITER}{batchId:N}")
        };

        if (canMoveToCold)
        {
            buttons.Add(new NotificationButton(coldLabel, $"{TelegramBotConstants.CB_ACTION_FERM_COLD}{TelegramBotConstants.CB_DELIMITER}{batchId:N}"));
        }

        buttons.Add(new NotificationButton($"⏳ +6 {hourSuffix}", $"{TelegramBotConstants.CB_ACTION_FERM_EXTEND}{TelegramBotConstants.CB_DELIMITER}{batchId:N}{TelegramBotConstants.CB_DELIMITER}{TelegramBotConstants.SNOOZE_6_HOURS_MIN}"));
        buttons.Add(new NotificationButton($"⏳ +12 {hourSuffix}", $"{TelegramBotConstants.CB_ACTION_FERM_EXTEND}{TelegramBotConstants.CB_DELIMITER}{batchId:N}{TelegramBotConstants.CB_DELIMITER}{TelegramBotConstants.SNOOZE_12_HOURS_MIN}"));

        return buttons;
    }

    public static string GetCallbackFermentationCompleted(string batchNumber, decimal weightKg, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"✅ Ферментацію <code>{safeName}</code> завершено (вихід: {weightKg:0.##} кг).",
            CULTURE_EN => $"✅ Fermentation <code>{safeName}</code> completed (output: {weightKg:0.##} kg).",
            _ => $"✅ Ферментация <code>{safeName}</code> завершена (выход: {weightKg:0.##} кг)."
        };
    }

    public static string GetCallbackFermentationMovedToCold(string batchNumber, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"❄️ Партію <code>{safeName}</code> переведено в холод.",
            CULTURE_EN => $"❄️ Batch <code>{safeName}</code> moved to cold storage.",
            _ => $"❄️ Партия <code>{safeName}</code> переведена в холод."
        };
    }

    public static string FormatMinutes(int totalMinutes, string? languageCode)
    {
        var culture = NormalizeCulture(languageCode);
        if (totalMinutes < 60)
        {
            return culture switch
            {
                CULTURE_UK => $"{totalMinutes} хв",
                CULTURE_EN => $"{totalMinutes} min",
                _ => $"{totalMinutes} мин"
            };
        }

        var hours = totalMinutes / 60;
        var mins = totalMinutes % 60;
        return culture switch
        {
            CULTURE_UK => mins > 0 ? $"{hours} год {mins} хв" : $"{hours} год",
            CULTURE_EN => mins > 0 ? $"{hours}h {mins}m" : $"{hours}h",
            _ => mins > 0 ? $"{hours} ч {mins} мин" : $"{hours} ч"
        };
    }

    private static string NormalizeCulture(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) return CULTURE_RU;
        if (languageCode.StartsWith(CULTURE_UK, StringComparison.OrdinalIgnoreCase)) return CULTURE_UK;
        if (languageCode.StartsWith(CULTURE_EN, StringComparison.OrdinalIgnoreCase)) return CULTURE_EN;
        return CULTURE_RU;
    }
}