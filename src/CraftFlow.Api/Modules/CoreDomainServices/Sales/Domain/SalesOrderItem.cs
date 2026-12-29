using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public sealed class SalesOrderItem : Entity
{
    private const decimal PERCENT_DIVISOR = 100m;
    private const decimal MAX_DISCOUNT_PERCENT = 100m;

    public Guid SalesOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? StockLotId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal FulfilledQuantity { get; private set; }
    public decimal RemainingQuantity => Math.Max(0m, Quantity - FulfilledQuantity);
    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercentage { get; private set; }
    public string DiscountSource { get; private set; } = DiscountCalculator.SOURCE_NONE;
    public decimal LineTotalAmount { get; private set; }

    private SalesOrderItem() { }

    public static SalesOrderItem Create(
        Guid stockLotId,
        decimal quantity,
        decimal unitPrice,
        decimal discountPercentage = 0m,
        string discountSource = DiscountCalculator.SOURCE_NONE,
        Guid? productId = null)
    {
        if (stockLotId == Guid.Empty || quantity <= 0 || unitPrice < 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        if (discountPercentage < 0m || discountPercentage > MAX_DISCOUNT_PERCENT)
            throw new ArgumentOutOfRangeException(nameof(discountPercentage), ErrorCodes.General.VALIDATION_ERROR);

        var multiplier = 1m - (discountPercentage / PERCENT_DIVISOR);
        var lineTotal = Math.Round(quantity * unitPrice * multiplier, 2);

        return new SalesOrderItem
        {
            Id = Guid.NewGuid(),
            ProductId = productId ?? Guid.Empty,
            StockLotId = stockLotId,
            Quantity = quantity,
            FulfilledQuantity = 0m,
            UnitPrice = unitPrice,
            DiscountPercentage = discountPercentage,
            DiscountSource = discountSource,
            LineTotalAmount = lineTotal
        };
    }

    public static SalesOrderItem CreatePreOrder(
        Guid productId,
        decimal quantity,
        decimal unitPrice,
        decimal discountPercentage = 0m,
        string discountSource = DiscountCalculator.SOURCE_NONE)
    {
        if (productId == Guid.Empty || quantity <= 0 || unitPrice < 0)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        if (discountPercentage < 0m || discountPercentage > MAX_DISCOUNT_PERCENT)
            throw new ArgumentOutOfRangeException(nameof(discountPercentage), ErrorCodes.General.VALIDATION_ERROR);

        var multiplier = 1m - (discountPercentage / PERCENT_DIVISOR);
        var lineTotal = Math.Round(quantity * unitPrice * multiplier, 2);

        return new SalesOrderItem
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            StockLotId = null,
            Quantity = quantity,
            FulfilledQuantity = 0m,
            UnitPrice = unitPrice,
            DiscountPercentage = discountPercentage,
            DiscountSource = discountSource,
            LineTotalAmount = lineTotal
        };
    }

    internal void RegisterFulfillment(decimal shippedQuantity)
    {
        if (shippedQuantity <= 0m) return;
        FulfilledQuantity = Math.Min(Quantity, FulfilledQuantity + shippedQuantity);
    }
}