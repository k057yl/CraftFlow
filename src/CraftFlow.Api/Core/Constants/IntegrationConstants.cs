namespace CraftFlow.Api.Core.Constants;
public class IntegrationConstants
{
    public static class Brevo
    {
        public const string API_BASE_URL = "https://api.brevo.com/v3/";
        public const string SEND_EMAIL_ENDPOINT = "smtp/email";
        public const string API_KEY_HEADER = "api-key";
        public const string API_KEY_CONFIG_PATH = "Brevo:ApiKey";
        public const string FROM_EMAIL_CONFIG_PATH = "Brevo:FromEmail";
        public const string FROM_NAME_CONFIG_PATH = "Brevo:FromName";
        public const string DEFAULT_FROM_NAME = "CraftFlow System";
    }

    public static class Telegram
    {
        public const string BOT_TOKEN_CONFIG_PATH = "Telegram:BotToken";
        public const string BOT_USERNAME_CONFIG_PATH = "Telegram:BotUsername";
        public const string ADMIN_CHAT_ID_CONFIG_PATH = "Telegram:AdminChatId";
        public const string SEND_MESSAGE_URL_FORMAT = "https://api.telegram.org/bot{0}/sendMessage";
        public const string PARSE_MODE_HTML = "HTML";
        public const string START_COMMAND = "/start";
        public const int POLLING_RESTART_DELAY_SECONDS = 5;
    }
}