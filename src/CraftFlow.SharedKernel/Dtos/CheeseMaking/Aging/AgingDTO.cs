namespace CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;

public record AgingChamberDto(Guid Id, string Name);

public record AgingLotSummaryDto(
    Guid LotId = default,
    Guid Id = default,
    string BatchNumber = "",
    string Name = "",
    string ChamberName = "",
    int UnitsCount = 0,
    decimal InitialQuantity = 0m,
    int DaysInChamber = 0,
    int TargetDays = 0,
    bool IsReadyForRelease = false
);

public record AgingReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? Temperature,
    decimal? HumidityPercentage,
    decimal? SampleWeightKg,
    bool Flipped,
    bool WashedOrBrushed,
    string? SensoryNotes
);

public record GetAgingLotDetailsDto(
    Guid LotId,
    Guid ProductId,
    string ProductName,
    string UnitName,
    decimal TotalBatchCost,
    decimal InitialQuantity,
    int UnitsCount
);

public sealed record GetAgingLotItemDto(
    Guid Id,
    string ItemNumber,
    decimal InitialWeight,
    decimal CurrentWeight,
    int State,
    string? DiscardReason
);

public record ReleaseFromAgingRequest(
    Guid AgingLotId,
    Guid TargetWarehouseId,
    decimal ActualFinalQuantity,
    int UnitsCount,
    decimal UnitPrice,
    string? CustomBatchNumber,
    List<Guid>? StorageLocationIds,
    List<decimal>? HeadWeights
);

public record TransferToAgingRequest(
    Guid ProductionBatchId,
    Guid AgingChamberId,
    int MinAgingDays,
    int UnitsCount,
    string? CustomBatchNumber
);