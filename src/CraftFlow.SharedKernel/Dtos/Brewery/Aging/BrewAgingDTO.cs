using CraftFlow.SharedKernel.Enums.Brewery;

namespace CraftFlow.SharedKernel.Dtos.Brewery.Aging;

public sealed record BrewAgingChamberDto(
    Guid Id,
    string Name,
    decimal TargetTemperature,
    decimal? MaxCapacityLiters);

public sealed record CreateBrewAgingChamberRequest(
    string Name,
    decimal TargetTemperature,
    decimal? MaxCapacityLiters = null);

public sealed record TransferBrewBatchToAgingRequest(
    Guid BrewAgingChamberId,
    int UnitsCount,
    Guid? StorageLocationId = null,
    IReadOnlyList<decimal>? UnitVolumes = null);

public sealed record ReleaseBrewAgingLotRequest(
    IReadOnlyList<decimal>? FinalVolumes = null);

public sealed record DiscardBrewAgingLotRequest(
    string Reason,
    IReadOnlyList<Guid>? ItemIds = null);

public sealed record AddBrewAgingReadingRequest(
    decimal? Temperature,
    decimal? GravityPlato,
    decimal? Ph,
    decimal? PressureBar,
    string? SensoryNotes);

public sealed record BrewAgingLotItemDto(
    Guid Id,
    string ItemNumber,
    decimal InitialVolume,
    decimal CurrentVolume,
    BrewAgingItemState State,
    string? DiscardReason);

public sealed record BrewAgingReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? Temperature,
    decimal? GravityPlato,
    decimal? Ph,
    decimal? PressureBar,
    string? SensoryNotes);

public sealed record BrewAgingLotDto(
    Guid Id,
    Guid ProductionBatchId,
    Guid ProductId,
    Guid AgingChamberId,
    Guid? StorageLocationId,
    string BatchNumber,
    int UnitsCount,
    decimal InitialQuantity,
    decimal CurrentQuantity,
    BrewAgingState State,
    DateTime PlacedAt,
    DateTime TargetReleaseDate,
    DateTime? ActualReleaseDate,
    IReadOnlyList<BrewAgingLotItemDto> Items,
    IReadOnlyList<BrewAgingReadingDto> Readings);

public sealed record DiscardBrewAgingItemsRequest(
    IReadOnlyList<Guid> ItemIds,
    string Reason
);