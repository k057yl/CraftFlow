using CraftFlow.SharedKernel.Enums.MeatProcessing;

namespace CraftFlow.SharedKernel.Dtos.MeatProcessing;

public sealed record AdvanceMeatStageRequest(
    MeatBatchStage NextStage);