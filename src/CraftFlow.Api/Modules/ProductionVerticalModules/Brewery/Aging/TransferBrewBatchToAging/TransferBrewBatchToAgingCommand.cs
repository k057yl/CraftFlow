using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.TransferBrewBatchToAging;

public sealed record TransferBrewBatchToAgingCommand(
    Guid BrewBatchId,
    TransferBrewBatchToAgingRequest Request) : IRequest<Result<Guid>>;