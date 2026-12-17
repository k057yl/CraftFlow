using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.GetMeatBatches;

public sealed record GetMeatBatchesQuery(bool IncludeClosed = false)
    : IRequest<Result<IReadOnlyList<MeatBatchDto>>>;