using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;
using Stateless;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Domain;

public sealed class SalesOrder : AggregateRoot, ITenantEntity
{
    private const int MAX_NOTES_LENGTH = 500;

    private StateMachine<OrderState, OrderTrigger>? _stateMachine;
    private readonly List<SalesOrderItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public OrderState Status { get; private set; }
    public decimal SubtotalAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DesiredDeliveryDate { get; private set; }
    public DateTime? ShippedAt { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<SalesOrderItem> Items => _items.AsReadOnly();

    private SalesOrder() { }

    public static SalesOrder Create(
        Guid tenantId,
        Guid customerId,
        Guid warehouseId,
        DateTime? desiredDeliveryDate = null,
        string? notes = null)
    {
        if (tenantId == Guid.Empty || customerId == Guid.Empty || warehouseId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        var trimmedNotes = string.IsNullOrWhiteSpace(notes)
            ? null
            : (notes.Trim().Length > MAX_NOTES_LENGTH ? notes.Trim()[..MAX_NOTES_LENGTH] : notes.Trim());

        var order = new SalesOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            WarehouseId = warehouseId,
            Status = OrderState.DRAFT,
            SubtotalAmount = 0m,
            DiscountAmount = 0m,
            TotalAmount = 0m,
            CreatedAt = DateTime.UtcNow,
            DesiredDeliveryDate = desiredDeliveryDate?.ToUniversalTime(),
            Notes = trimmedNotes
        };

        order.InitStateMachine();
        return order;
    }

    public void AddItem(
        Guid stockLotId,
        decimal quantity,
        decimal unitPrice,
        decimal discountPercentage = 0m,
        string discountSource = DiscountCalculator.SOURCE_NONE,
        Guid? productId = null)
    {
        EnsureMachine();
        if (Status != OrderState.DRAFT)
            throw new InvalidOperationException(ErrorCodes.Sales.INVALID_ORDER_STATUS);

        var item = SalesOrderItem.Create(stockLotId, quantity, unitPrice, discountPercentage, discountSource, productId);
        _items.Add(item);

        RecalculateAmounts();
    }

    public void AddPreOrderItem(
        Guid productId,
        decimal quantity,
        decimal unitPrice,
        decimal discountPercentage = 0m,
        string discountSource = DiscountCalculator.SOURCE_NONE)
    {
        EnsureMachine();
        if (Status != OrderState.DRAFT)
            throw new InvalidOperationException(ErrorCodes.Sales.INVALID_ORDER_STATUS);

        var item = SalesOrderItem.CreatePreOrder(productId, quantity, unitPrice, discountPercentage, discountSource);
        _items.Add(item);

        RecalculateAmounts();
    }

    public void ApplyFulfillment(IReadOnlyDictionary<Guid, decimal> shippedByProductId)
    {
        EnsureMachine();
        if (Status is not (OrderState.DRAFT or OrderState.CONFIRMED or OrderState.PARTIALLY_SHIPPED))
            throw new InvalidOperationException(ErrorCodes.Sales.INVALID_ORDER_STATUS);

        var remainingToAllocate = shippedByProductId
            .Where(kv => kv.Value > 0m)
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        foreach (var item in _items)
        {
            if (item.RemainingQuantity <= 0m) continue;
            if (!remainingToAllocate.TryGetValue(item.ProductId, out var availableQty) || availableQty <= 0m) continue;

            var allocated = Math.Min(item.RemainingQuantity, availableQty);
            item.RegisterFulfillment(allocated);
            remainingToAllocate[item.ProductId] = availableQty - allocated;
        }

        if (_items.All(i => i.RemainingQuantity <= 0m))
        {
            ShippedAt = DateTime.UtcNow;
            _stateMachine!.Fire(OrderTrigger.SHIP);
        }
        else if (_items.Any(i => i.FulfilledQuantity > 0m) && Status != OrderState.PARTIALLY_SHIPPED)
        {
            _stateMachine!.Fire(OrderTrigger.SHIP_PARTIAL);
        }
    }

    private void RecalculateAmounts()
    {
        SubtotalAmount = _items.Sum(i => Math.Round(i.Quantity * i.UnitPrice, 2));
        TotalAmount = _items.Sum(i => i.LineTotalAmount);
        DiscountAmount = SubtotalAmount - TotalAmount;
    }

    public void Confirm()
    {
        EnsureMachine();
        _stateMachine!.Fire(OrderTrigger.CONFIRM);
    }

    public void Ship()
    {
        EnsureMachine();
        foreach (var item in _items.Where(i => i.RemainingQuantity > 0m))
        {
            item.RegisterFulfillment(item.RemainingQuantity);
        }

        ShippedAt = DateTime.UtcNow;
        _stateMachine!.Fire(OrderTrigger.SHIP);
    }

    public void Cancel()
    {
        EnsureMachine();
        _stateMachine!.Fire(OrderTrigger.CANCEL);
    }

    private void EnsureMachine()
    {
        if (_stateMachine is null)
            InitStateMachine();
    }

    private void InitStateMachine()
    {
        _stateMachine = new StateMachine<OrderState, OrderTrigger>(
            () => Status,
            s => Status = s
        );

        _stateMachine.Configure(OrderState.DRAFT)
            .Permit(OrderTrigger.CONFIRM, OrderState.CONFIRMED)
            .Permit(OrderTrigger.SHIP_PARTIAL, OrderState.PARTIALLY_SHIPPED)
            .Permit(OrderTrigger.SHIP, OrderState.SHIPPED)
            .Permit(OrderTrigger.CANCEL, OrderState.CANCELLED);

        _stateMachine.Configure(OrderState.CONFIRMED)
            .Permit(OrderTrigger.SHIP_PARTIAL, OrderState.PARTIALLY_SHIPPED)
            .Permit(OrderTrigger.SHIP, OrderState.SHIPPED)
            .Permit(OrderTrigger.CANCEL, OrderState.CANCELLED);

        _stateMachine.Configure(OrderState.PARTIALLY_SHIPPED)
            .Permit(OrderTrigger.SHIP, OrderState.SHIPPED)
            .Permit(OrderTrigger.CANCEL, OrderState.CANCELLED);

        _stateMachine.Configure(OrderState.SHIPPED);
        _stateMachine.Configure(OrderState.CANCELLED);
    }
}