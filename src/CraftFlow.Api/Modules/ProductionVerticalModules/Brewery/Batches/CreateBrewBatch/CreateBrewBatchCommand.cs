using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.CreateBrewBatch;

public record CreateBrewBatchCommand(
    Guid RecipeId,
    Guid WarehouseId,
    Guid DestinationWarehouseId,
    Guid EquipmentLocationId,
    decimal PlannedVolumeLiters,
    decimal TargetTemperature,
    decimal? OriginalGravityPlato = null,
    decimal? InitialPh = null,
    string? BatchName = null,
    Guid? ResponsibleUserId = null,
    int? CustomDurationMinutes = null
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
}