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
        public const int MAX_FREE_MONTHLY_BATCHES = 4;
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