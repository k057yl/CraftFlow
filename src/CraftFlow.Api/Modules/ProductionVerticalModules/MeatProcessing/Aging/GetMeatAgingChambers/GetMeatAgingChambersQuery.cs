using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.GetMeatAgingChambers;

public sealed record GetMeatAgingChambersQuery() : IRequest<Result<IReadOnlyList<MeatAgingChamberDto>>>;