using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.ReleaseBrewAgingLot;

public sealed record ReleaseBrewAgingLotCommand(
    Guid BrewAgingLotId,
    ReleaseBrewAgingLotRequest Request) : IRequest<Result>;