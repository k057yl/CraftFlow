namespace CraftFlow.SharedKernel.Dtos.MeatProcessing;

public sealed record CompleteMeatBatchRequest(
    decimal ActualOutputQuantity,
    int UnitsCount,
    decimal? OverheadPercentage,
    string? BatchNumber);