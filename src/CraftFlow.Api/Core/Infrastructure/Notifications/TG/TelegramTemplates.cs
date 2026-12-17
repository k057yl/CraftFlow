using System.Net;

namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public static class TelegramTemplates
{
    private const string CULTURE_UK = "uk";
    private const string CULTURE_EN = "en";
    private const string CULTURE_RU = "ru";
    private const int MINUTES_PER_HOUR = 60;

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
            CULTURE_UK => $"⏳ <b>Час етапу вийшов!</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Час у роботі:</b> {durationFormatted}\nЗавершіть етап та внесіть фактичний вихід у застосунку CraftFlow.",
            CULTURE_EN => $"⏳ <b>Stage timer finished!</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Duration:</b> {durationFormatted}\nComplete the stage and record actual output in CraftFlow.",
            _ => $"⏳ <b>Время этапа вышло!</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Время в работе:</b> {durationFormatted}\nЗавершите этап и внесите фактический выход в приложении CraftFlow."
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

    public static string GetCallbackBatchNotAvailable(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        CULTURE_UK => "⚠️ Активних організацій не знайдено.",
        CULTURE_EN => "⚠️ No active organizations found.",
        _ => "⚠️ Активные организации не найдены."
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
            CULTURE_UK => $"⏳ <b>Час ферментації вийшов!</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Час у роботі:</b> {durationFormatted}\nЗавершіть партію або переведіть у холод у застосунку CraftFlow.",
            CULTURE_EN => $"⏳ <b>Fermentation timer finished!</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Duration:</b> {durationFormatted}\nComplete the batch or move to cold storage in CraftFlow.",
            _ => $"⏳ <b>Время ферментации вышло!</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Время в работе:</b> {durationFormatted}\nЗавершите партию или переведите в холод в приложении CraftFlow."
        };
    }

    public static string GetBrewBatchStarted(string batchNumber, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"🍺 <b>Варку пива запущено</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Планова тривалість:</b> {durationFormatted}",
            CULTURE_EN => $"🍺 <b>Brewing Started</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Target duration:</b> {durationFormatted}",
            _ => $"🍺 <b>Варка пива запущена</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Плановая длительность:</b> {durationFormatted}"
        };
    }

    public static string GetBrewBatchCompleted(string batchNumber, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"⏳ <b>Час етапу пивоваріння вийшов!</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Час у роботі:</b> {durationFormatted}\nЗавершіть партію або переведіть на дозрівання у застосунку CraftFlow.",
            CULTURE_EN => $"⏳ <b>Brewing timer finished!</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Duration:</b> {durationFormatted}\nComplete the batch or move to conditioning in CraftFlow.",
            _ => $"⏳ <b>Время этапа пивоварения вышло!</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Время в работе:</b> {durationFormatted}\nЗавершите партию или переведите на дображивание в приложении CraftFlow."
        };
    }

    public static string GetMeatBatchStarted(string batchNumber, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"🥩 <b>Партію м'яса закладено</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Планова тривалість:</b> {durationFormatted}",
            CULTURE_EN => $"🥩 <b>Meat Batch Started</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Target duration:</b> {durationFormatted}",
            _ => $"🥩 <b>Партия мяса заложена</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Плановая длительность:</b> {durationFormatted}"
        };
    }

    public static string GetMeatBatchCompleted(string batchNumber, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchNumber);
        var durationFormatted = FormatMinutes(targetDurationMinutes, languageCode);
        return NormalizeCulture(languageCode) switch
        {
            CULTURE_UK => $"⏳ <b>Час етапу м'ясопереробки вийшов!</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Час у роботі:</b> {durationFormatted}\nЗавершіть партію або переведіть на наступний етап у застосунку CraftFlow.",
            CULTURE_EN => $"⏳ <b>Meat processing timer finished!</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Duration:</b> {durationFormatted}\nComplete the batch or advance its stage in CraftFlow.",
            _ => $"⏳ <b>Время этапа мясопереработки вышло!</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Время в работе:</b> {durationFormatted}\nЗавершите партию или переведите на следующий этап в приложении CraftFlow."
        };
    }

    public static string FormatMinutes(int totalMinutes, string? languageCode)
    {
        var culture = NormalizeCulture(languageCode);
        if (totalMinutes < MINUTES_PER_HOUR)
        {
            return culture switch
            {
                CULTURE_UK => $"{totalMinutes} хв",
                CULTURE_EN => $"{totalMinutes} min",
                _ => $"{totalMinutes} мин"
            };
        }

        var hours = totalMinutes / MINUTES_PER_HOUR;
        var mins = totalMinutes % MINUTES_PER_HOUR;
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