using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.GetBrewAgingLots;

public sealed record GetBrewAgingLotsQuery(bool IncludeClosed = false) : IRequest<Result<IReadOnlyList<BrewAgingLotDto>>>;