namespace CraftFlow.SharedKernel.Constants.Endpoints;
public class SalesConstants
{
    public const string CUSTOMERS = "api/sales/customers";
    public const string ORDERS_SHIP = "api/sales/orders/ship";
    public const string SALES_STOCK_INFO = "api/sales/stock-info";
    public const string SALES_STOCK_DETAIL_INFO = "api/sales/stock-lots/{lotId:guid}/details";
    public const string CUSTOMERS_BY_ID = "/api/sales/customers/{id:guid}";
    public const string DISCOUNT_POLICY = "/api/sales/discount-policy";
    public const string PROMOS = "/api/sales/promos";
}
