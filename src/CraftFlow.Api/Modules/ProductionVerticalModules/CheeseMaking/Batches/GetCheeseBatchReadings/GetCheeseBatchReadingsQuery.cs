using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.GetCheeseBatchReadings;

public record GetCheeseBatchReadingsQuery(Guid CheeseBatchId) : IRequest<Result<List<CheeseReadingDto>>>;