using CraftFlow.Api.Core.Authorization;
using CraftFlow.Api.Core.Behaviors;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.GetAgingLotReadings;

public record GetAgingLotReadingsQuery(Guid LotId)
    : IRequest<Result<List<AgingReadingDto>>>, IRequirePermission, IRequireModule
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_VIEW;
    public AppModule RequiredModule => AppModule.CHEESE_MAKING;
}