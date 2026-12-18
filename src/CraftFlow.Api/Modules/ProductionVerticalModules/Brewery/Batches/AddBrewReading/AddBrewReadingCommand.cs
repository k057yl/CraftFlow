using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.AddBrewReading;

public record AddBrewReadingCommand(
    Guid BrewBatchId,
    decimal? GravityPlato,
    decimal? Ph,
    decimal? Temperature,
    decimal? PressureBar,
    bool DryHoppedOrTransferred,
    string? SensoryNotes
) : IRequest<Result<Guid>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
}