using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.GetMeatAgingLots;

public sealed record GetMeatAgingLotsQuery(bool IncludeClosed = false) : IRequest<Result<IReadOnlyList<MeatAgingLotDto>>>;