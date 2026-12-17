using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.CreateMeatAgingChamber;

public sealed record CreateMeatAgingChamberCommand(CreateMeatAgingChamberRequest Request) : IRequest<Result<Guid>>;