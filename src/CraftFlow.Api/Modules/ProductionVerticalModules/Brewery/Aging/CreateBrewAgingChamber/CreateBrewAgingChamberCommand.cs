using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.CreateBrewAgingChamber;

public sealed record CreateBrewAgingChamberCommand(CreateBrewAgingChamberRequest Request) : IRequest<Result<Guid>>;