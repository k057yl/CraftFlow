using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Batches.AddMeatReading;

public sealed record AddMeatReadingCommand(Guid BatchId, AddMeatReadingRequest Request) : IRequest<Result<Guid>>;