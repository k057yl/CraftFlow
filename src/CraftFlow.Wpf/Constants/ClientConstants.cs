namespace CraftFlow.Wpf.Constants;

public static class ClientConstants
{
    public const string APP_TITLE = "Craft Flow";
    public const string API_BASE_URL = "https://localhost:7203/";
    public const string BEARER_SCHEME = "Bearer";
    public const string CURRENCY_FORMAT = "${0:F2}";
    public const string NOT_AVAILABLE = "N/A";

    public static class Cultures
    {
        public const string RU = "ru-RU";
        public const string UA = "uk-UA";
        public const string EN = "en-US";
    }

    public static class Themes
    {
        public const string LIGHT = "Light";
        public const string DARK = "Dark";
    }

    public static class SortConstants
    {
        public const string EXPIRATION_ASC = "EXPIRATION_ASC";
        public const string EXPIRATION_DESC = "EXPIRATION_DESC";
        public const string QUANTITY_DESC = "QUANTITY_DESC";
        public const string SUPPLIER = "SUPPLIER";
    }

    public static class Icons
    {
        public const string RAW_MATERIAL = "🥛";
        public const string PRODUCTION_BATCH = "🧀";
        public const string AGING_LOT = "⏳";
        public const string FINISHED_PRODUCT = "📦";
        public const string CHECKMARK_SUFFICIENT = "✔";
    }
}