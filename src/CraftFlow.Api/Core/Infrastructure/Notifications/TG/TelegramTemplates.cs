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

    private static string NormalizeCulture(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) return "ru";
        if (languageCode.StartsWith("uk", StringComparison.OrdinalIgnoreCase)) return "uk";
        if (languageCode.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return "en";
        return "ru";
    }
}