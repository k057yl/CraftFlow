using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.AddBrewAgingReading;

public sealed record AddBrewAgingReadingCommand(
    Guid BrewAgingLotId,
    AddBrewAgingReadingRequest Request) : IRequest<Result<Guid>>;