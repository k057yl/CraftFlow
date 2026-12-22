using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.CompleteBrewBatch;

public record CompleteBrewBatchCommand(
    Guid BrewBatchId,
    decimal ActualOutputQuantity,
    int UnitsCount,
    decimal? OverheadPercentage,
    string? BatchNumber,
    List<decimal>? ItemWeights = null,
    decimal? UnitPrice = null,
    bool RequiresAging = false,
    Guid? AgingChamberId = null,
    int? MinAgingDays = null,
    Guid? StorageLocationId = null,
    DateTime? ExpirationDate = null
) : IRequest<Result>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
}