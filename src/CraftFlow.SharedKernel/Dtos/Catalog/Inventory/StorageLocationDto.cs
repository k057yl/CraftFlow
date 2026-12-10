using CraftFlow.SharedKernel.Enums.Inventory;

namespace CraftFlow.SharedKernel.Dtos.Catalog.Inventory;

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