using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.AddCheeseReading;

public record AddCheeseReadingCommand(
    Guid CheeseBatchId,
    decimal? Temperature,
    decimal? Ph,
    decimal? AcidityTurner,
    bool RennetAddedOrCurdCut,
    string? SensoryNotes
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
}