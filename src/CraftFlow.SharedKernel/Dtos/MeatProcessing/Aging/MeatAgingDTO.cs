using CraftFlow.SharedKernel.Enums.MeatProcessing;

namespace CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;

public sealed record MeatAgingChamberDto(
    Guid Id,
    string Name,
    decimal TargetTemperature,
    decimal TargetHumidity);

public sealed record CreateMeatAgingChamberRequest(
    string Name,
    decimal TargetTemperature,
    decimal TargetHumidity);

public sealed record MeatAgingLotItemDto(
    Guid Id,
    string ItemNumber,
    decimal InitialWeightKg,
    decimal CurrentWeightKg,
    MeatAgingItemState State,
    string? DiscardReason);

public sealed record MeatAgingReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? Temperature,
    decimal? HumidityPercentage,
    decimal? SampleWeightKg,
    bool Turned,
    bool Smoked,
    string? SensoryNotes);

public sealed record MeatAgingLotDto(
    Guid Id,
    Guid ProductionBatchId,
    Guid ProductId,
    Guid MeatAgingChamberId,
    Guid? StorageLocationId,
    string BatchNumber,
    int UnitsCount,
    decimal InitialQuantityKg,
    decimal CurrentQuantityKg,
    decimal ShrinkagePercentage,
    MeatAgingState State,
    DateTime PlacedAt,
    DateTime TargetReleaseDate,
    DateTime? ActualReleaseDate,
    IReadOnlyList<MeatAgingLotItemDto> Items,
    IReadOnlyList<MeatAgingReadingDto> Readings);

public sealed record TransferMeatBatchToAgingRequest(
    Guid MeatAgingChamberId,
    int UnitsCount,
    Guid? StorageLocationId,
    IReadOnlyList<decimal>? ItemWeights);

public sealed record AddMeatAgingReadingRequest(
    decimal? Temperature,
    decimal? HumidityPercentage,
    decimal? SampleWeightKg,
    bool Turned,
    bool Smoked,
    string? SensoryNotes);

public sealed record ReleaseMeatAgingLotRequest(
    IReadOnlyList<decimal>? FinalWeights);

public sealed record DiscardMeatAgingLotRequest(
    IReadOnlyList<Guid>? ItemIds,
    string Reason);

public sealed record DiscardMeatAgingItemsRequest(
    IReadOnlyList<Guid> ItemIds,
    string Reason
);