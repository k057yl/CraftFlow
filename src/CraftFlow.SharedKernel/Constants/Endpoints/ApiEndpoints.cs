namespace CraftFlow.SharedKernel.Constants.Endpoints;

public static class ApiEndpoints
{
    public static class Accounts
    {
        public const string REGISTER = "api/accounts/register";
        public const string LOGIN = "api/accounts/login";
        public const string VERIFY_OTP = "api/accounts/verify-otp";
        public const string RESEND_OTP = "api/accounts/resend-otp";
        public const string DELETE_ACCOUNT = "api/accounts/account";
        public const string DELETE_ACCOUNT_CONFIRM = "api/accounts/account/confirm";

        public const string USERS = "api/accounts/users";
        public const string USERS_LOOKUP = "api/accounts/users/lookup";
        public const string USER_TOGGLE_STATUS = "api/accounts/users/{id:guid}/toggle-status";

        public const string ORGANIZATIONS = "api/accounts/organizations";
        public const string ORGANIZATION_TOGGLE_STATUS = "api/accounts/organizations/{id:guid}/toggle-status";

        public static string ToggleUserStatus(Guid id) => $"api/accounts/users/{id}/toggle-status";
        public static string ToggleOrganizationStatus(Guid id) => $"api/accounts/organizations/{id}/toggle-status";
    }

    public static class Telegram
    {
        public const string STATUS = "api/telegram/status";
        public const string LINK = "api/telegram/link";
        public const string UNLINK = "api/telegram/unlink";
        public const string TOGGLE_NOTIFICATIONS = "api/telegram/notifications";
    }

    public static class Subscriptions
    {
        public const string PLANS = "api/subscriptions/plans";
        public const string MY_SUBSCRIPTIONS = "api/subscriptions/my";
        public const string REQUEST_INVOICE = "api/subscriptions/request-invoice";
        public const string ACTIVATE_FREE_MODULE = "api/subscriptions/activate-free";
        public const string TEST_CONFIRM = "api/subscriptions/confirm";

        public const string PENDING_INVOICES = "api/subscriptions/invoices/pending";
        public const string APPROVE_INVOICE = "api/subscriptions/invoices/{id:guid}/approve";
        public const string REJECT_INVOICE = "api/subscriptions/invoices/{id:guid}/reject";

        public const string ORGANIZATION_MANAGE = "api/subscriptions/organizations/{id:guid}/manage";
        public const string ORGANIZATION_PAYMENTS = "api/subscriptions/organizations/{id:guid}/payments";

        public static string ApproveInvoice(Guid id) => $"api/subscriptions/invoices/{id}/approve";
        public static string RejectInvoice(Guid id) => $"api/subscriptions/invoices/{id}/reject";
        public static string ManageOrganization(Guid id) => $"api/subscriptions/organizations/{id}/manage";
        public static string GetOrganizationPayments(Guid id) => $"api/subscriptions/organizations/{id}/payments";
    }

    public static class Catalog
    {
        public const string UOM = "api/catalog/units-of-measure";
        public const string RAW_MATERIALS = "api/catalog/raw-materials";
        public const string PRODUCTS = "api/catalog/products";
        public const string RECIPES = "api/catalog/recipes";
    }

    public static class Inventory
    {
        public const string WAREHOUSES = "inventory/warehouses";
        public const string WAREHOUSES_LOCATIONS = "inventory/warehouses/locations";
        public const string WAREHOUSES_LOCATIONS_WRITE_OFF = "inventory/warehouses/locations/write-off";

        public const string STOCK_LOTS = "inventory/stock-lots";
        public const string STOCK_LOTS_RAW = "inventory/stock-lots/raw";
        public const string STOCK_LOTS_PRODUCTS = "inventory/stock-lots/products";
        public const string STOCK_LOTS_BATCH = "inventory/stock-lots/batch";
        public const string STOCK_LOTS_WRITE_OFF = "inventory/stock-lots/write-off";
        public const string STOCK_LOTS_SEMI_FINISHED = "inventory/stock-lots/semi-finished";
    }

    public static class Purchasing
    {
        public const string SUPPLIERS = "api/purchasing/suppliers";
        public const string SUPPLIER_BY_ID = "api/purchasing/suppliers/{id:guid}";
        public const string SUPPLIER_TOGGLE_ACTIVE = "api/purchasing/suppliers/{id:guid}/toggle-active";

        public const string PURCHASE_ORDERS = "api/purchasing/purchase-orders";
        public const string PURCHASE_ORDER_BY_ID = "api/purchasing/purchase-orders/{id:guid}";
        public const string PURCHASE_ORDER_SUBMIT = "api/purchasing/purchase-orders/{id:guid}/submit";
        public const string PURCHASE_ORDER_CANCEL = "api/purchasing/purchase-orders/{id:guid}/cancel";
        public const string PURCHASE_ORDERS_RECEIVE = "api/purchasing/purchase-orders/receive";

        public static string SupplierById(Guid id) => $"api/purchasing/suppliers/{id}";
        public static string ToggleSupplierActive(Guid id) => $"api/purchasing/suppliers/{id}/toggle-active";
        public static string PurchaseOrderById(Guid id) => $"api/purchasing/purchase-orders/{id}";
        public static string SubmitPurchaseOrder(Guid id) => $"api/purchasing/purchase-orders/{id}/submit";
        public static string CancelPurchaseOrder(Guid id) => $"api/purchasing/purchase-orders/{id}/cancel";
    }

    public static class Sales
    {
        public const string CUSTOMERS = "api/sales/customers";
        public const string CUSTOMER_BY_ID = "api/sales/customers/{id:guid}";
        public const string DISCOUNT_POLICY = "api/sales/discount-policy";
        public const string PROMOS = "api/sales/promos";
        public const string PRE_ORDERS = "api/sales/pre-orders";
        public const string PRE_ORDER_CANCEL = "api/sales/pre-orders/{id:guid}/cancel";
        public const string ORDERS_SHIP = "api/sales/orders/ship";
        public const string STOCK_INFO = "api/sales/stock-info";
        public const string STOCK_LOT_DETAILS = "api/sales/stock-lots/{lotId:guid}/details";

        public static string CustomerById(Guid id) => $"api/sales/customers/{id}";
        public static string CancelPreOrder(Guid id) => $"api/sales/pre-orders/{id}/cancel";
        public static string StockLotDetails(Guid lotId) => $"api/sales/stock-lots/{lotId}/details";
    }

    public static class Finance
    {
        public const string PRODUCTION_COSTING = "api/finance/costing";
        public const string BATCH_COSTING_BY_ID = "api/finance/costing/{id:guid}";
        public const string ESTIMATE_COST = "api/finance/estimate-cost";

        public static string GetBatchCost(Guid id) => $"api/finance/costing/{id}";
    }

    public static class Mrp
    {
        public const string REQUIREMENTS = "api/mrp/requirements";
        public const string CREATE_PURCHASE_ORDER = "api/mrp/create-purchase-order";
        public const string CALCULATE_BATCH_REQUIREMENTS = "api/mrp/calculate-batch-requirements";
        public const string CALCULATE_MAX_OUTPUT = "api/mrp/calculate-max-output";
    }

    public static class Sanitation
    {
        public const string BASE = "api/sanitation";
        public const string RULES = "api/sanitation/rules";
        public const string FACILITIES_STATUS = "api/sanitation/facilities-status";
        public const string WAREHOUSE_HISTORY = "api/sanitation/warehouses/{warehouseId:guid}/history";
        public const string WAREHOUSE_DETAILS = "api/sanitation/details/{targetType}/{targetId:guid}";

        public const string TASKS = "api/sanitation/tasks";
        public const string TASKS_SCHEDULE = "api/sanitation/tasks/schedule";
        public const string TASKS_VERIFY = "api/sanitation/tasks/verify";
        public const string TASKS_START = "api/sanitation/tasks/start";
        public const string TASKS_COMPLETE = "api/sanitation/tasks/complete";
        public const string TASKS_CANCEL = "api/sanitation/tasks/cancel";
        public const string TASKS_AD_HOC = "api/sanitation/tasks/ad-hoc";
        public const string TASKS_START_NEW = "api/sanitation/tasks/start-new";

        public static string WarehouseHistory(Guid warehouseId) => $"api/sanitation/warehouses/{warehouseId}/history";
        public static string WarehouseDetails(object targetType, Guid targetId) => $"api/sanitation/details/{targetType}/{targetId}";
    }

    public static class Traceability
    {
        public const string FORWARD = "api/traceability/forward";
        public const string BACKWARD = "api/traceability/backward";
        public const string FORWARD_LOTS = "api/traceability/forward/lots";
        public const string BACKWARD_LOTS = "api/traceability/backward/lots";
        public const string FORWARD_BY_LOT = "api/traceability/forward/{stockLotId:guid}";
        public const string BACKWARD_BY_LOT = "api/traceability/backward/{productStockLotId:guid}";
        public const string BATCH_HISTORY = "api/traceability/batch-history";

        public static string ForwardByLot(Guid stockLotId) => $"api/traceability/forward/{stockLotId}";
        public static string BackwardByLot(Guid productStockLotId) => $"api/traceability/backward/{productStockLotId}";
    }

    public static class Analytics
    {
        public const string DASHBOARD = "api/analytics/dashboard";
        public const string AUDIT_LOGS = "api/analytics/audit-logs";
    }

    public static class CheeseMaking
    {
        public const string BATCHES = "api/cheese-making/batches";
        public const string BATCH_BY_ID = "api/cheese-making/batches/{id:guid}";
        public const string BATCH_START_DRAFT = "api/cheese-making/batches/{id:guid}/start";
        public const string BATCHES_START = "api/cheese-making/batches/start";
        public const string BATCHES_PLAN = "api/cheese-making/batches/plan";
        public const string BATCHES_ACTIVE_SUMMARY = "api/cheese-making/batches/active-summary";
        public const string BATCHES_COMPLETE = "api/cheese-making/batches/complete";
        public const string BATCHES_CONSUME = "api/cheese-making/batches/consume-ingredient";
        public const string BATCHES_DISCARD = "api/cheese-making/batches/discard";
        public const string BATCHES_READY_AGING = "api/cheese-making/batches/ready-for-aging";
        public const string BATCH_READINGS = "api/cheese-making/batches/{id:guid}/readings";

        public const string AGING_CHAMBERS = "api/cheese-making/aging/chambers";
        public const string AGING_LOTS_ACTIVE = "api/cheese-making/aging/lots/active";
        public const string AGING_LOTS_TRANSFER = "api/cheese-making/aging/lots/transfer";
        public const string AGING_LOTS_RELEASE = "api/cheese-making/aging/lots/release";
        public const string AGING_LOTS_ACTIVE_SUMMARY = "api/cheese-making/aging/lots/active-summary";
        public const string AGING_LOTS_DISCARD_ITEMS = "api/cheese-making/aging/lots/active/discard-items";
        public const string AGING_READINGS = "readings";
        public const string AGING_LOT_READINGS = "api/cheese-making/aging/lots/{id:guid}/readings";

        public static string DeleteDraftBatch(Guid id) => $"api/cheese-making/batches/{id}";
        public static string StartDraftBatch(Guid id) => $"api/cheese-making/batches/{id}/start";
        public static string BatchReadings(Guid batchId) => $"api/cheese-making/batches/{batchId}/readings";
        public static string AddAgingReading(Guid lotId) => $"api/cheese-making/aging/lots/{lotId}/readings";
    }

    public static class Fermentation
    {
        public const string BASE = "api/fermentation";
        public const string BATCHES = "api/fermentation/batches";
        public const string READINGS = "readings";
        public const string MOVE_TO_COLD = "move-to-cold";
        public const string COMPLETE = "complete";
        public const string DISCARD = "discard";

        public const string BATCH_READINGS = "api/fermentation/batches/{id:guid}/readings";
        public const string BATCH_MOVE_TO_COLD = "api/fermentation/batches/{id:guid}/move-to-cold";
        public const string BATCH_COMPLETE = "api/fermentation/batches/{id:guid}/complete";
        public const string BATCH_DISCARD = "api/fermentation/batches/{id:guid}/discard";

        public static string AddReading(Guid batchId) => $"api/fermentation/batches/{batchId}/readings";
        public static string MoveToCold(Guid batchId) => $"api/fermentation/batches/{batchId}/move-to-cold";
        public static string Complete(Guid batchId) => $"api/fermentation/batches/{batchId}/complete";
        public static string Discard(Guid batchId) => $"api/fermentation/batches/{batchId}/discard";
    }

    public static class Brewery
    {
        public const string BASE = "api/brewery";
        public const string BATCHES = "api/brewery/batches";
        public const string BATCHES_ACTIVE_SUMMARY = "api/brewery/batches/active-summary";
        public const string READINGS = "readings";
        public const string COMPLETE = "complete";
        public const string DISCARD = "discard";

        public const string BATCH_READINGS = "api/brewery/batches/{id:guid}/readings";
        public const string BATCH_COMPLETE = "api/brewery/batches/{id:guid}/complete";
        public const string BATCH_DISCARD = "api/brewery/batches/{id:guid}/discard";
        public const string BATCH_TRANSFER_TO_AGING = "api/brewery/batches/{id:guid}/transfer-to-aging";

        public const string AGING_CHAMBERS = "api/brewery/aging/chambers";
        public const string AGING_LOTS = "api/brewery/aging/lots";
        public const string AGING_LOTS_ACTIVE = "api/brewery/aging/lots?includeClosed=false";
        public const string AGING_LOT_RELEASE = "api/brewery/aging/lots/{id:guid}/release";
        public const string AGING_LOT_DISCARD = "api/brewery/aging/lots/{id:guid}/discard";
        public const string AGING_LOT_DISCARD_ITEMS = "api/brewery/aging/lots/{id:guid}/discard-items";
        public const string AGING_LOT_READINGS = "api/brewery/aging/lots/{id:guid}/readings";

        public static string TransferToAging(Guid batchId) => $"api/brewery/batches/{batchId}/transfer-to-aging";
        public static string ReleaseAgingLot(Guid lotId) => $"api/brewery/aging/lots/{lotId}/release";
        public static string DiscardAgingLot(Guid lotId) => $"api/brewery/aging/lots/{lotId}/discard";
        public static string DiscardAgingLotItems(Guid lotId) => $"api/brewery/aging/lots/{lotId}/discard-items";
        public static string AddAgingReading(Guid lotId) => $"api/brewery/aging/lots/{lotId}/readings";
    }

    public static class MeatProcessing
    {
        public const string BASE = "api/meat-processing";
        public const string BATCHES = "api/meat-processing/batches";
        public const string BATCHES_ACTIVE_SUMMARY = "api/meat-processing/batches/active-summary";
        public const string READINGS = "readings";
        public const string ADVANCE_STAGE = "advance-stage";
        public const string COMPLETE = "complete";
        public const string DISCARD = "discard";

        public const string BATCH_READINGS = "api/meat-processing/batches/{id:guid}/readings";
        public const string BATCH_ADVANCE_STAGE = "api/meat-processing/batches/{id:guid}/advance-stage";
        public const string BATCH_COMPLETE = "api/meat-processing/batches/{id:guid}/complete";
        public const string BATCH_DISCARD = "api/meat-processing/batches/{id:guid}/discard";
        public const string BATCH_TRANSFER_TO_AGING = "api/meat-processing/batches/{id:guid}/transfer-to-aging";

        public const string AGING_CHAMBERS = "api/meat-processing/aging/chambers";
        public const string AGING_LOTS = "api/meat-processing/aging/lots";
        public const string AGING_LOTS_ACTIVE = "api/meat-processing/aging/lots?includeClosed=false";
        public const string AGING_LOT_RELEASE = "api/meat-processing/aging/lots/{id:guid}/release";
        public const string AGING_LOT_DISCARD = "api/meat-processing/aging/lots/{id:guid}/discard";
        public const string AGING_LOT_DISCARD_ITEMS = "api/meat-processing/aging/lots/{id:guid}/discard-items";
        public const string AGING_LOT_READINGS = "api/meat-processing/aging/lots/{id:guid}/readings";

        public static string TransferToAging(Guid batchId) => $"api/meat-processing/batches/{batchId}/transfer-to-aging";
        public static string ReleaseAgingLot(Guid lotId) => $"api/meat-processing/aging/lots/{lotId}/release";
        public static string DiscardAgingLot(Guid lotId) => $"api/meat-processing/aging/lots/{lotId}/discard";
        public static string AddAgingReading(Guid lotId) => $"api/meat-processing/aging/lots/{lotId}/readings";
        public static string DiscardAgingLotItems(Guid lotId) => $"api/meat-processing/aging/lots/{lotId}/discard-items";
    }
}