using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.CompleteMeatBatch;

public sealed record CompleteMeatBatchCommand(Guid BatchId, CompleteMeatBatchRequest Request) : IRequest<Result>;