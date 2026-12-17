namespace CraftFlow.SharedKernel.Dtos.Brewery;

public record BrewReadingDto(
    Guid Id,
    DateTime RecordedAt,
    decimal? GravityPlato,
    decimal? Ph,
    decimal? Temperature,
    decimal? PressureBar,
    bool DryHoppedOrTransferred,
    string? SensoryNotes
);