namespace CraftFlow.Api.Core.Constants;

public static class DbIndexes
{
    public static class Identity
    {
        public const string IX_USERS_TENANT_EMAIL = "IX_USERS_TENANT_EMAIL";
        public const string IX_USERS_TENANT_ROLE_ACTIVE = "IX_USERS_TENANT_ROLE_ACTIVE";
        public const string IX_USERS_EMAIL = "IX_USERS_EMAIL";
        public const string IX_ORGANIZATIONS_RETENTION_CHECK = "IX_ORGANIZATIONS_RETENTION_CHECK";
        public const string IX_USERS_OTP_EXPIRATION = "IX_USERS_OTP_EXPIRATION";
        public const string IX_MEMBERS_TENANT_USER = "IX_MEMBERS_TENANT_USER";
        public const string IX_MEMBERS_TENANT_ROLE_ACTIVE = "IX_MEMBERS_TENANT_ROLE_ACTIVE";
        public const string IX_SYSTEM_ADMINS_USER_ID = "IX_SYSTEM_ADMINS_USER_ID";
        public const string IX_AUDIT_LOGS_TENANT_CREATED_AT = "IX_AUDIT_LOGS_TENANT_CREATED_AT";
        public const string IX_USERS_TELEGRAM_CHAT_ID = "IX_USERS_TELEGRAM_CHAT_ID";
        public const string IX_USERS_TELEGRAM_LINK_TOKEN = "IX_USERS_TELEGRAM_LINK_TOKEN";
    }

    public static class Inventory
    {
        public const string IX_STOCK_LOTS_LOOKUP = "IX_STOCK_LOTS_LOOKUP";
        public const string IX_STORAGE_LOCATIONS_TENANT_WAREHOUSE = "IX_STORAGE_LOCATIONS_TENANT_WAREHOUSE";
    }

    public static class Aging
    {
        public const string IX_AGING_CHAMBERS_TENANT_NAME = "IX_AGING_CHAMBERS_TENANT_NAME";
        public const string IX_AGING_LOTS_CHAMBER = "IX_AGING_LOTS_CHAMBER";
        public const string IX_AGING_LOTS_BATCH = "IX_AGING_LOTS_BATCH";
        public const string IX_AGING_LOT_ITEMS_LOT = "IX_AGING_LOT_ITEMS_LOT";
        public const string IX_AGING_LOTS_TENANT_STATE = "IX_AGING_LOTS_TENANT_STATE";
        public const string IX_AGING_READINGS_LOT_RECORDED_AT = "IX_AGING_READINGS_LOT_RECORDED_AT";
    }

    public static class Procurement
    {
        public const string IX_SUPPLIERS_TENANT_NAME = "IX_SUPPLIERS_TENANT_NAME";
        public const string IX_SUPPLIERS_TENANT_TAX_ID = "IX_SUPPLIERS_TENANT_TAX_ID";
        public const string IX_PURCHASE_ORDERS_SUPPLIER = "IX_PURCHASE_ORDERS_SUPPLIER";
        public const string IX_PURCHASE_ORDERS_TENANT_STATUS = "IX_PURCHASE_ORDERS_TENANT_STATUS";
        public const string IX_PURCHASE_ORDER_ITEMS_ORDER = "IX_PURCHASE_ORDER_ITEMS_ORDER";
    }

    public static class Sales
    {
        public const string IX_CUSTOMERS_TENANT_NAME = "IX_CUSTOMERS_TENANT_NAME";
        public const string IX_SALES_ORDERS_CUSTOMER = "IX_SALES_ORDERS_CUSTOMER";
        public const string IX_SALES_ORDERS_TENANT_STATUS = "IX_SALES_ORDERS_TENANT_STATUS";
        public const string IX_SALES_ORDER_ITEMS_ORDER = "IX_SALES_ORDER_ITEMS_ORDER";
        public const string IX_SALES_PROMOS_TENANT_ACTIVE_DATES = "IX_SALES_PROMOS_TENANT_ACTIVE_DATES";
    }

    public static class Subscriptions
    {
        public const string IX_ACCESS_KEYS_HASH = "IX_ACCESS_KEYS_HASH";
        public const string IX_SUBSCRIPTION_PLANS_CODE = "IX_SUBSCRIPTION_PLANS_CODE";
        public const string IX_ACCESS_KEYS_TENANT = "IX_ACCESS_KEYS_TENANT";
    }

    public static class Sanitation
    {
        public const string IX_SANITATION_RULES_TENANT_TARGET = "IX_SANITATION_RULES_TENANT_TARGET";
        public const string IX_SANITATION_TASKS_TENANT_STATUS = "IX_SANITATION_TASKS_TENANT_STATUS";
        public const string IX_SANITATION_TASKS_TENANT_TARGET = "IX_SANITATION_TASKS_TENANT_TARGET";
        public const string IX_SANITATION_LOGS_TENANT_TASK = "IX_SANITATION_LOGS_TENANT_TASK";
        public const string IX_SANITATION_LOGS_TENANT_TARGET = "IX_SANITATION_LOGS_TENANT_TARGET";
    }

    public static class Fermentation
    {
        public const string IX_FERMENTATION_BATCHES_TENANT_STAGE = "IX_FERMENTATION_BATCHES_TENANT_STAGE";
        public const string IX_FERMENTATION_BATCHES_PRODUCTION_BATCH = "IX_FERMENTATION_BATCHES_PRODUCTION_BATCH";
        public const string IX_FERMENTATION_READINGS_BATCH_RECORDED_AT = "IX_FERMENTATION_READINGS_BATCH_RECORDED_AT";
        public const string IX_FERMENTATION_CONSUMED_INGREDIENTS_TENANT = "IX_FERMENTATION_CONSUMED_INGREDIENTS_TENANT_ID";
        public const string IX_FERMENTATION_CONSUMED_INGREDIENTS_BATCH = "IX_FERMENTATION_CONSUMED_INGREDIENTS_BATCH_ID";
    }

    public static class CheeseMaking
    {
        public const string IX_CHEESE_BATCHES_TIMER_MONITORING = "IX_CHEESE_BATCHES_TIMER_MONITORING";
        public const string IX_CHEESE_CONSUMED_INGREDIENTS_BATCH = "IX_CHEESE_CONSUMED_INGREDIENTS_BATCH";
    }

    public static class Brewery
    {
        public const string IX_BREW_BATCHES_TENANT_STAGE = "IX_BREW_BATCHES_TENANT_STAGE";
        public const string IX_BREW_CONSUMED_INGREDIENTS_TENANT = "IX_BREW_CONSUMED_INGREDIENTS_TENANT";
        public const string IX_BREW_CONSUMED_INGREDIENTS_BATCH = "IX_BREW_CONSUMED_INGREDIENTS_BATCH";
        public const string IX_BREW_READINGS_BATCH_RECORDED_AT = "IX_BREW_READINGS_BATCH_RECORDED_AT";
    }

    public static class MeatProcessing
    {
        public const string IX_MEAT_BATCHES_TENANT_STAGE = "IX_MEAT_BATCHES_TENANT_STAGE";
        public const string IX_MEAT_CONSUMED_INGREDIENTS_TENANT = "IX_MEAT_CONSUMED_INGREDIENTS_TENANT";
        public const string IX_MEAT_CONSUMED_INGREDIENTS_BATCH = "IX_MEAT_CONSUMED_INGREDIENTS_BATCH";
        public const string IX_MEAT_READINGS_BATCH_RECORDED_AT = "IX_MEAT_READINGS_BATCH_RECORDED_AT";
    }
}