using System.Net;

namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public static class TelegramTemplates
{
    public static string GetWelcomeWithoutToken(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        "uk" => "Для прив'язки акаунту перейдіть за посиланням із налаштувань профілю в CraftFlow.",
        "en" => "To link your account, please follow the link from your profile settings in CraftFlow.",
        _ => "Для привязки аккаунта перейдите по ссылке из настроек профиля в CraftFlow."
    };

    public static string GetLinkSuccess(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        "uk" => "✅ Акаунт CraftFlow успішно прив'язано. Сповіщення надходитимуть сюди.",
        "en" => "✅ Your CraftFlow account has been successfully linked. Notifications will be sent here.",
        _ => "✅ Аккаунт CraftFlow успешно привязан. Уведомления будут приходить сюда."
    };

    public static string GetLinkError(string? languageCode) => NormalizeCulture(languageCode) switch
    {
        "uk" => "❌ Посилання недійсне або застаріле. Згенеруйте нове у застосунку.",
        "en" => "❌ The link is invalid or expired. Please generate a new one in the app.",
        _ => "❌ Ссылка недействительна или устарела. Сгенерируйте новую в приложении."
    };

    public static string GetCheeseBatchStarted(string batchName, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        return NormalizeCulture(languageCode) switch
        {
            "uk" => $"🧀 <b>Варку запущено</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Планова тривалість:</b> {targetDurationMinutes} хв.",
            "en" => $"🧀 <b>Batch Started</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Target duration:</b> {targetDurationMinutes} min.",
            _ => $"🧀 <b>Варка запущена</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Плановая длительность:</b> {targetDurationMinutes} мин."
        };
    }

    public static string GetCheeseBatchPreCompletionWarning(string batchName, int minutesLeft, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        return NormalizeCulture(languageCode) switch
        {
            "uk" => $"⏰ <b>Нагадування: варка скоро завершиться</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Залишилось:</b> ~{minutesLeft} хв. Підготуйтеся до зливу сироватки або формування головок.",
            "en" => $"⏰ <b>Reminder: Batch finishing soon</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Remaining:</b> ~{minutesLeft} min. Prepare for whey draining or curd molding.",
            _ => $"⏰ <b>Напоминание: варка скоро завершится</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Осталось:</b> ~{minutesLeft} мин. Подготовьтесь к сливу сыворотки или формованию головок."
        };
    }

    public static string GetCheeseBatchCompleted(string batchName, int targetDurationMinutes, string? languageCode)
    {
        var safeName = WebUtility.HtmlEncode(batchName);
        return NormalizeCulture(languageCode) switch
        {
            "uk" => $"⏳ <b>Час варки вийшов!</b>\n\n<b>Партія:</b> <code>{safeName}</code>\n<b>Час у роботі:</b> {targetDurationMinutes} хв.\nПора зливати сироватку або формувати головки!",
            "en" => $"⏳ <b>Batch timer finished!</b>\n\n<b>Batch:</b> <code>{safeName}</code>\n<b>Duration:</b> {targetDurationMinutes} min.\nTime to drain whey or mold the curd!",
            _ => $"⏳ <b>Время варки вышло!</b>\n\n<b>Партия:</b> <code>{safeName}</code>\n<b>Время в работе:</b> {targetDurationMinutes} мин.\nПора сливать сыворотку или формировать головки!"
        };
    }

    private static string NormalizeCulture(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) return "ru";
        if (languageCode.StartsWith("uk", StringComparison.OrdinalIgnoreCase)) return "uk";
        if (languageCode.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return "en";
        return "ru";
    }
}