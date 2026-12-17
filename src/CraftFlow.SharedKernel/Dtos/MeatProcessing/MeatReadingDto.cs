namespace CraftFlow.SharedKernel.Dtos.MeatProcessing;

public sealed record MeatReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? CurrentWeightKg,
    decimal? Temperature,
    decimal? HumidityPercentage,
    bool TurnedOrSmoked,
    string? SensoryNotes);