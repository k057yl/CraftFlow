using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;

namespace CraftFlow.SharedKernel.Dtos.Inventory;

public record CreateStorageLocationRequest(
        string Name,
        string LocationType,
        Guid? WarehouseId = null,
        Guid? ChamberId = null,
        decimal? Capacity = null
    );

public record ProductStockLotLookupDto(Guid Id, string Name);

public record StockLotDto(
    Guid Id,
    string ItemName,
    string WarehouseName,
    string? SupplierName,
    decimal Quantity,
    decimal UnitPrice,
    string? BatchNumber,
    DateTime CreatedDate,
    DateTime? ExpirationDate,
    bool IsExpired,
    bool IsExpiringSoon,
    string? StorageLocationsInfo,
    string UnitOfMeasureCode = ""
);

public record RawStockLotLookupDto(Guid Id, string Name);

public sealed record ReceiveStockBatchRequest(
    Guid SupplierId,
    Guid WarehouseId,
    string? InvoiceNumber,
    List<StockReceiptLineDto> Items
);

public record StockLotGridDto(
    Guid Id,
    string ItemName,
    string WarehouseName,
    string? SupplierName,
    decimal Quantity,
    decimal UnitPrice,
    string? BatchNumber,
    DateTime CreatedDate,
    DateTime? ExpirationDate,
    bool IsExpired,
    bool IsExpiringSoon,
    string? StorageLocationsInfo
);

public sealed record StockReceiptLineDto(
    Guid ItemId,
    decimal Quantity,
    decimal UnitPrice,
    Guid UnitOfMeasureId = default,
    string? BatchNumber = null,
    DateTime? ExpirationDate = null,
    List<Guid>? StorageLocationIds = null
);

public record StorageLocationDto(
    Guid Id,
    string Name,
    StorageLocationType LocationType,
    Guid? WarehouseId,
    string? WarehouseName,
    Guid? ChamberId,
    string? ChamberName,
    decimal? Capacity,
    decimal CurrentVolume,
    bool IsOccupied,
    int BatchesProcessedCount,
    int WashCycleBatchInterval,
    DateTime? LastWashedAt,
    DateTime? NextWashDueDate,
    string MaintenanceStatus,
    string? UnitOfMeasure = null
)
{
    public StorageLocationStatus Status => Enum.TryParse<StorageLocationStatus>(MaintenanceStatus, true, out var parsedStatus)
        ? parsedStatus
        : StorageLocationStatus.AVAILABLE;

    public decimal FreeCapacity => Capacity.HasValue
        ? Math.Max(0m, Capacity.Value - CurrentVolume)
        : decimal.MaxValue;

    public string FreeCapacityDisplay => Capacity.HasValue
        ? $"{FreeCapacity:N0}"
        : "∞";

    public string LocationTypeKey => $"STORAGE_LOCATION_TYPE_{LocationType}";
}

public record WarehouseDto(
    Guid Id,
    string Name,
    string? Address,
    WarehouseType Type,
    AppModule? TargetModule = null);