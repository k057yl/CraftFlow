using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.AddMeatAgingReading;

public sealed record AddMeatAgingReadingCommand(
    Guid MeatAgingLotId,
    AddMeatAgingReadingRequest Request) : IRequest<Result<Guid>>;