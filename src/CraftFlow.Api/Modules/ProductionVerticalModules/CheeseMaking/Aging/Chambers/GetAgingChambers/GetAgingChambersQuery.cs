using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Chambers.GetAgingChambers;
public record GetAgingChambersQuery : IRequest<Result<List<AgingChamberDto>>>;