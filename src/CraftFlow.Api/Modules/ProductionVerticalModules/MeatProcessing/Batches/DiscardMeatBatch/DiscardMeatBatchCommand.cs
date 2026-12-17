using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.DiscardMeatBatch;

public sealed record DiscardMeatBatchCommand(Guid BatchId, DiscardMeatBatchRequest Request) : IRequest<Result>;