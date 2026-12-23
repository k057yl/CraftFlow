using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.Events;

public sealed record MeatBatchCompletedEvent(
    Guid BatchId,
    Guid RecipeId,
    Guid DestinationWarehouseId,
    decimal ActualOutputQuantity,
    int UnitsCount,
    bool RequiresAging,
    IReadOnlyList<decimal>? ItemWeights = null,
    DateTime? ExpirationDate = null,
    decimal? UnitPrice = null
) : INotification;