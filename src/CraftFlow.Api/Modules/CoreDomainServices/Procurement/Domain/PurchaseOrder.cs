using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Domain;

namespace CraftFlow.Api.Modules.CoreDomainServices.Procurement.Domain;

public sealed class PurchaseOrder : AggregateRoot, ITenantEntity
{
    private readonly List<PurchaseOrderItem> _items = [];

    public Guid TenantId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public PurchaseOrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<PurchaseOrderItem> Items => _items.AsReadOnly();

    private PurchaseOrder() { }

    public static PurchaseOrder Create(Guid tenantId, Guid supplierId, Guid warehouseId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        return new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SupplierId = supplierId,
            WarehouseId = warehouseId,
            Status = PurchaseOrderStatus.DRAFT,
            TotalAmount = 0,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void AddItem(Guid rawMaterialId, decimal quantity, decimal unitPrice)
    {
        if (Status != PurchaseOrderStatus.DRAFT)
            throw new InvalidOperationException(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS);

        var item = PurchaseOrderItem.Create(rawMaterialId, quantity, unitPrice);
        _items.Add(item);
        TotalAmount += quantity * unitPrice;
    }

    public void Submit()
    {
        if (Status != PurchaseOrderStatus.DRAFT)
            throw new InvalidOperationException(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS);

        Status = PurchaseOrderStatus.SUBMITTED;
    }

    public void MarkAsReceived()
    {
        if (Status != PurchaseOrderStatus.SUBMITTED)
            throw new InvalidOperationException(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS);

        Status = PurchaseOrderStatus.RECEIVED;
    }

    public void UpdateDraft(Guid supplierId, Guid warehouseId, IEnumerable<(Guid RawMaterialId, decimal Quantity, decimal UnitPrice)> items)
    {
        if (Status != PurchaseOrderStatus.DRAFT)
            throw new InvalidOperationException(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS);

        if (supplierId == Guid.Empty || warehouseId == Guid.Empty)
            throw new ArgumentException(ErrorCodes.General.VALUE_REQUIRED);

        SupplierId = supplierId;
        WarehouseId = warehouseId;

        _items.Clear();
        TotalAmount = 0m;

        foreach (var (rawMaterialId, quantity, unitPrice) in items.Where(x => x.Quantity > 0))
        {
            var item = PurchaseOrderItem.Create(rawMaterialId, quantity, unitPrice);
            _items.Add(item);
            TotalAmount += quantity * unitPrice;
        }
    }

    public void Cancel()
    {
        if (Status == PurchaseOrderStatus.RECEIVED)
            throw new InvalidOperationException(ErrorCodes.Procurement.PURCHASE_ORDER_INVALID_STATUS);

        Status = PurchaseOrderStatus.CANCELLED;
    }
}
