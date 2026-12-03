using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public sealed class SalesOrderItem : Entity
{
    public Guid SalesOrderId { get; private set; }
    public Guid StockLotId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercentage { get; private set; }
    public string DiscountSource { get; private set; } = "NONE";
    public decimal LineTotalAmount { get; private set; }

    private SalesOrderItem() { }

    public static SalesOrderItem Create(
        Guid stockLotId,
        decimal quantity,
        decimal unitPrice,
        decimal discountPercentage = 0m,
        string discountSource = "NONE")
    {
        if (stockLotId == Guid.Empty || quantity <= 0 || unitPrice < 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        if (discountPercentage < 0m || discountPercentage > 100m)
            throw new ArgumentOutOfRangeException(nameof(discountPercentage), ErrorCodes.General.VALIDATION_ERROR);

        var multiplier = 1m - (discountPercentage / 100m);
        var lineTotal = Math.Round(quantity * unitPrice * multiplier, 2);

        return new SalesOrderItem
        {
            Id = Guid.NewGuid(),
            StockLotId = stockLotId,
            Quantity = quantity,
            UnitPrice = unitPrice,
            DiscountPercentage = discountPercentage,
            DiscountSource = discountSource,
            LineTotalAmount = lineTotal
        };
    }
}