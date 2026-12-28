namespace CraftFlow.Api.Modules.CoreDomainServices.Traceability.TraceabilityRead;

internal sealed class LotLookupRow
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

internal sealed class ForwardTraceabilityHeader
{
    public Guid RawMaterialStockLotId { get; set; }
    public string RawMaterialBatchNumber { get; set; } = string.Empty;
    public string RawMaterialName { get; set; } = string.Empty;
    public decimal InitialQuantity { get; set; }
    public decimal CurrentStockQuantity { get; set; }
    public string UnitOfMeasure { get; set; } = string.Empty;
    public Guid? SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public DateTime? ReceivedDate { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public bool IsSemiFinished { get; set; }
}

internal sealed class ForwardBatchRow
{
    public Guid ProductionBatchId { get; set; }
    public string BatchName { get; set; } = string.Empty;
    public int BatchStatusInt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public decimal PlannedQuantity { get; set; }
    public decimal ActualQuantity { get; set; }
    public string? EquipmentName { get; set; }
    public string? ResponsibleUserEmail { get; set; }
    public string? DiscardReason { get; set; }
    public DateTime? LastSanitationAt { get; set; }
}

internal sealed class BatchOutputLotRow
{
    public Guid ProductStockLotId { get; set; }
    public string ProductBatchNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal CurrentStockQuantity { get; set; }
    public string UnitOfMeasure { get; set; } = string.Empty;
    public decimal InitialReceivedWeight { get; set; }
    public int AgingDays { get; set; }
    public string? ChamberName { get; set; }
    public string? LocationName { get; set; }
}

internal sealed class BackwardHeaderRow
{
    public Guid ProductStockLotId { get; set; }
    public string? ProductBatchNumber { get; set; }
    public string? ProductName { get; set; }
    public decimal CurrentStockQuantity { get; set; }
    public int UnitsCount { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public string? UnitOfMeasure { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public Guid? ProductionBatchId { get; set; }
    public string? BatchName { get; set; }
    public int BatchStatusInt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public decimal PlannedQuantity { get; set; }
    public decimal BrewOutputQuantity { get; set; }
    public string? EquipmentName { get; set; }
    public string? ResponsibleUserEmail { get; set; }
    public string? DiscardReason { get; set; }
    public DateTime? BatchLastSanitationAt { get; set; }
    public int AgingDays { get; set; }
    public string? ChamberName { get; set; }
    public string? LocationName { get; set; }
    public DateTime? ChamberLastSanitationAt { get; set; }
    public Guid? SalesOrderId { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
}

internal sealed class BackwardIngredientRow
{
    public Guid? RawMaterialStockLotId { get; set; }
    public string? RawMaterialName { get; set; }
    public string? BatchNumber { get; set; }
    public decimal QuantityUsed { get; set; }
    public string? UnitOfMeasure { get; set; }
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
}