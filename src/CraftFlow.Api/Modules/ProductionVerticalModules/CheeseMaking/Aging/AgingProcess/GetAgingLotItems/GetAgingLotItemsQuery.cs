using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.GetAgingLotItems;
public sealed record GetAgingLotItemsQuery(Guid AgingLotId) : IRequest<Result<List<GetAgingLotItemDto>>>;