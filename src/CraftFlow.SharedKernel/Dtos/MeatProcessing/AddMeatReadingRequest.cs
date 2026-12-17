namespace CraftFlow.SharedKernel.Dtos.MeatProcessing;

public sealed record AddMeatReadingRequest(
    decimal? CurrentWeightKg,
    decimal? Temperature,
    decimal? HumidityPercentage,
    bool TurnedOrSmoked,
    string? SensoryNotes);