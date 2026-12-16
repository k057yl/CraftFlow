using CraftFlow.Api.Core.Authorization;
using CraftFlow.Api.Core.Behaviors;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.AddAgingReading;

public record AddAgingReadingCommand(
    Guid AgingLotId,
    decimal? Temperature,
    decimal? HumidityPercentage,
    decimal? SampleWeightKg,
    bool Flipped,
    bool WashedOrBrushed,
    string? SensoryNotes
) : IRequest<Result<AgingReadingDto>>, IRequirePermission, IRequireModule
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_EXECUTE;
    public AppModule RequiredModule => AppModule.CHEESE_MAKING;
}