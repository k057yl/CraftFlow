using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.DiscardMeatAgingLot;

public sealed record DiscardMeatAgingLotCommand(
    Guid MeatAgingLotId,
    DiscardMeatAgingLotRequest Request) : IRequest<Result>;