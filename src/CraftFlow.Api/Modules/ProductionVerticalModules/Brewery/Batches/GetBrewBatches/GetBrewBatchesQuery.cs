using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Batches.GetBrewBatches;

public record GetBrewBatchesQuery(bool IncludeCompleted = false) : IRequest<Result<List<BrewBatchDto>>>;