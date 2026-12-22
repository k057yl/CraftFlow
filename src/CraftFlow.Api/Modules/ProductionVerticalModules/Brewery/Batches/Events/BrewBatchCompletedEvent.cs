using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.Events;

public sealed record BrewBatchCompletedEvent(
    Guid BatchId,
    Guid RecipeId,
    Guid DestinationWarehouseId,
    decimal ActualOutputQuantity,
    int UnitsCount,
    bool RequiresAging,
    IReadOnlyList<decimal>? ItemVolumes = null,
    DateTime? ExpirationDate = null,
    decimal? UnitPrice = null
) : INotification;