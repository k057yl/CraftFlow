using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.ReleaseMeatAgingLot;

public sealed record ReleaseMeatAgingLotCommand(
    Guid MeatAgingLotId,
    ReleaseMeatAgingLotRequest Request) : IRequest<Result>;