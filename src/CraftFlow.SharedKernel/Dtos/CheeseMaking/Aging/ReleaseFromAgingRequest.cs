namespace CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;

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