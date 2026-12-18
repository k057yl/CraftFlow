using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.DiscardBrewAgingLot;

public sealed record DiscardBrewAgingLotCommand(
    Guid BrewAgingLotId,
    DiscardBrewAgingLotRequest Request) : IRequest<Result>;