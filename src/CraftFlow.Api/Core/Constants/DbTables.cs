namespace CraftFlow.Api.Core.Constants;

public static class DbTables
{
    // --- ACCOUNTS (schema: accounts) ---
    public const string USERS = "users";
    public const string SYSTEM_ADMINS = "system_admins";
    public const string ORGANIZATIONS = "organizations";
    public const string ORGANIZATION_MEMBERS = "organization_members";
    public const string AUDIT_LOGS = "audit_logs";

    // --- CATALOG (schema: catalog) ---
    public const string UNITS_OF_MEASURE = "units_of_measure";
    public const string RAW_MATERIALS = "raw_materials";
    public const string PRODUCTS = "products";
    public const string RECIPES = "recipes";
    public const string RECIPE_INGREDIENTS = "recipe_ingredients";

    // --- INVENTORY (schema: inventory) ---
    public const string WAREHOUSES = "warehouses";
    public const string STORAGE_LOCATIONS = "storage_locations";
    public const string STOCK_LOTS = "stock_lots";
    public const string STOCK_LOT_ITEMS = "stock_lot_items";
    public const string STOCK_LOT_STORAGE_LOCATIONS = "stock_lot_storage_locations";

    // --- PURCHASING (schema: purchasing) ---
    public const string SUPPLIERS = "suppliers";
    public const string PURCHASE_ORDERS = "purchase_orders";
    public const string PURCHASE_ORDER_ITEMS = "purchase_order_items";

    // --- SALES (schema: sales) ---
    public const string CUSTOMERS = "customers";
    public const string SALES_ORDERS = "sales_orders";
    public const string SALES_ORDER_ITEMS = "sales_order_items";
    public const string SALES_PROMOS = "sales_promos";

    // --- SAAS / SUBSCRIPTIONS (schema: saas) ---
    public const string SUBSCRIPTION_PLANS = "subscription_plans";
    public const string TENANT_SUBSCRIPTIONS = "tenant_subscriptions";
    public const string SUBSCRIPTION_PAYMENTS = "subscription_payments";
    public const string SUBSCRIPTION_INVOICES = "subscription_invoices";

    // --- SANITATION (schema: sanitation) ---
    public const string SANITATION_RULES = "sanitation_rules";
    public const string SANITATION_TASKS = "sanitation_tasks";
    public const string SANITATION_LOGS = "sanitation_logs";

    // --- VERTICAL MODULE: CHEESE MAKING (schema: cheese_making) ---
    public const string CHEESE_BATCHES = "cheese_batches";
    public const string CHEESE_READINGS = "cheese_readings";
    public const string CHEESE_CONSUMED_INGREDIENTS = "cheese_consumed_ingredients";
    public const string CHEESE_AGING_CHAMBERS = "cheese_aging_chambers";
    public const string CHEESE_AGING_LOTS = "cheese_aging_lots";
    public const string CHEESE_AGING_LOT_ITEMS = "cheese_aging_lot_items";
    public const string CHEESE_AGING_READINGS = "cheese_aging_readings";

    // --- VERTICAL MODULE: FERMENTATION (schema: fermentation) ---
    public const string FERMENTATION_BATCHES = "fermentation_batches";
    public const string FERMENTATION_READINGS = "fermentation_readings";
    public const string FERMENTATION_CONSUMED_INGREDIENTS = "fermentation_consumed_ingredients";

    // --- VERTICAL MODULE: BREWERY (schema: brewery) ---
    public const string BREW_BATCHES = "brew_batches";
    public const string BREW_READINGS = "brew_readings";
    public const string BREW_CONSUMED_INGREDIENTS = "brew_consumed_ingredients";
    public const string BREW_AGING_CHAMBERS = "brew_aging_chambers";
    public const string BREW_AGING_LOTS = "brew_aging_lots";
    public const string BREW_AGING_LOT_ITEMS = "brew_aging_lot_items";
    public const string BREW_AGING_READINGS = "brew_aging_readings";

    // --- VERTICAL MODULE: MEAT PROCESSING (schema: meat_processing) ---
    public const string MEAT_BATCHES = "meat_batches";
    public const string MEAT_READINGS = "meat_readings";
    public const string MEAT_CONSUMED_INGREDIENTS = "meat_consumed_ingredients";
    public const string MEAT_AGING_CHAMBERS = "meat_aging_chambers";
    public const string MEAT_AGING_LOTS = "meat_aging_lots";
    public const string MEAT_AGING_LOT_ITEMS = "meat_aging_lot_items";
    public const string MEAT_AGING_READINGS = "meat_aging_readings";
}