using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.CreateMeatBatch;

public sealed record CreateMeatBatchCommand(CreateMeatBatchRequest Request) : IRequest<Result<Guid>>;