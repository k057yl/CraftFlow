using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Inventory.StockLots.ProduceSemiFinished;

public sealed record ProduceSemiFinishedCommand(
    Guid RecipeId,
    Guid SourceWarehouseId,
    Guid DestinationWarehouseId,
    decimal OutputQuantity,
    decimal? OverheadPercentage = null,
    string? BatchNumber = null,
    int? ShelfLifeDays = null,
    Guid? StorageLocationId = null
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
}