namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain
{
    public enum OrderState
    {
        DRAFT = 1,
        CONFIRMED = 2,
        SHIPPED = 3,
        CANCELLED = 4
    }

    public enum OrderTrigger
    {
        CONFIRM = 1,
        SHIP = 2,
        CANCEL = 3
    }
}