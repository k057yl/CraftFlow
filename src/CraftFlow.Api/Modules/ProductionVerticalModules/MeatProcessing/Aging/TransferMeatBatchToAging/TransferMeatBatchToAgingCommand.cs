using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.TransferMeatBatchToAging;

public sealed record TransferMeatBatchToAgingCommand(
    Guid MeatBatchId,
    TransferMeatBatchToAgingRequest Request) : IRequest<Result<Guid>>;