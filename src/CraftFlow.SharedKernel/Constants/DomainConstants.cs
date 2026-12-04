namespace CraftFlow.SharedKernel.Constants;

public static class DomainConstants
{
    public static class MultiTenancy
    {
        public const string DEFAULT_TENANT_ID_STRING = "00000000-0000-0000-0000-000000000001";
        public const string SYSTEM_USER_ID_STRING = "00000000-0000-0000-0000-000000000000";
    }

    public static class Billing
    {
        public const string PLAN_FREE_CODE = "FREE";
        public const string FREE_PLAN_SUFFIX = "_FREE";
        public const string DEFAULT_FREE_PLAN_CODE = "CHEESE_FREE";
        public const int MAX_FREE_MONTHLY_BATCHES = 4;
        public const decimal DEFAULT_ACTIVATION_PRICE = 990m;
        public const decimal UNLOCK_MODULE_PRICE = 10m;
        public const string ADMIN_PAYMENT_NOTIFICATION_EMAIL = "karakatsiyacraft@gmail.com";

        // Коды статусов и бейджей для локализации на клиенте
        public const string MODULE_NOT_CONNECTED_CODE = "SUB_MODULE_NOT_CONNECTED";
        public const string BADGE_ACTIVE_CODE = "SUB_BADGE_ACTIVE";
        public const string BADGE_FREE_CODE = "SUB_BADGE_FREE";
        public const string PLANS_NONE_CODE = "SUB_PLANS_NONE";
        public const string ORG_NAME_UNSPECIFIED_CODE = "SUB_ORG_UNSPECIFIED";

        // Коды описаний транзакций (SubscriptionPayment.Description)
        public const string PAYMENT_DESC_INVOICE_APPROVED = "SUB_PAY_INVOICE_APPROVED";
        public const string PAYMENT_DESC_INVOICE_REJECTED = "SUB_PAY_INVOICE_REJECTED";
        public const string PAYMENT_DESC_PLAN_ACTIVATED = "SUB_PAY_PLAN_ACTIVATED";
        public const string PAYMENT_DESC_EXTENDED = "SUB_PAY_EXTENDED";
        public const string PAYMENT_DESC_DAYS_ADJUSTED = "SUB_PAY_DAYS_ADJUSTED";
        public const string PAYMENT_DESC_MODULE_UNLOCKED = "SUB_PAY_MODULE_UNLOCKED";
    }

    public static class Inventory
    {
        public const decimal LOW_STOCK_MIN_QUANTITY = 50.0m;
        public const int MONITOR_INTERVAL_MINUTES = 5;
        public const string DEFAULT_WEIGHT_UNIT = "KG";
        public const int EXPIRING_SOON_DAYS = 7;
        public const string NO_BATCH_NUMBER = "-";
        public const string EMPTY_PLACEHOLDER = "—";
    }

    public static class Sanitation
    {
        public const string DEFAULT_CHEMICALS_CODE = "DEFAULT_ALKALINE_DISINFECTANT";
        public const int DEFAULT_INTERVAL_DAYS = 7;
        public const int DUE_SOON_THRESHOLD_DAYS = 2;

        public const string NOTE_AD_HOC_EXPRESS_WASH = "SANITATION_NOTE_AD_HOC_EXPRESS_WASH";
        public const string TARGET_DEFAULT = "SANITATION_TARGET_DEFAULT";
        public const string ROLE_PERFORMER = "SANITATION_ROLE_PERFORMER";
        public const string ROLE_VERIFIER = "SANITATION_ROLE_VERIFIER";

        public const string STATUS_IN_PROGRESS = "SANITATION_STATUS_IN_PROGRESS";
        public const string STATUS_OK = "SANITATION_STATUS_OK";
        public const string STATUS_OVERDUE = "SANITATION_STATUS_OVERDUE";
        public const string STATUS_DUE_SOON = "SANITATION_STATUS_DUE_SOON";
    }

    public static class Numbering
    {
        public const string LOT_NUMBER_FORMAT = "LOT-{0:yyyyMMdd}-{1}";
        public const string BATCH_PREFIX = "BATCH-";
    }

    public static class Catalog
    {
        public const string UNKNOWN_MATERIAL_NAME = "UNKNOWN_MATERIAL";
    }

    public static class Defaults
    {
        public const string DEFAULT_MATERIAL_NAME = "UNKNOWN_MATERIAL";
        public const string DEFAULT_CHAMBER_NAME = "NO_AGING";
        public const string DEFAULT_CUSTOMER_NAME = "RETAIL_OR_UNASSIGNED";
    }
}