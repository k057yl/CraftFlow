using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.GetBrewAgingChambers;

public sealed record GetBrewAgingChambersQuery() : IRequest<Result<IReadOnlyList<BrewAgingChamberDto>>>;