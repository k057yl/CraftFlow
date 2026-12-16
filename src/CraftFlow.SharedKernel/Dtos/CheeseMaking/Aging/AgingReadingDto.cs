namespace CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;

public record AgingReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? Temperature,
    decimal? HumidityPercentage,
    decimal? SampleWeightKg,
    bool Flipped,
    bool WashedOrBrushed,
    string? SensoryNotes
);