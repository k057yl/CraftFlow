using CraftFlow.SharedKernel.Enums.Brewery;

namespace CraftFlow.SharedKernel.Dtos.Brewery;

public record BrewBatchDto(
    Guid Id,
    string BatchNumber,
    string RecipeName,
    decimal PlannedVolumeLiters,
    decimal? OriginalGravityPlato,
    decimal? CurrentGravityPlato,
    decimal? CalculatedAbv,
    decimal? CurrentPh,
    decimal TargetTemperature,
    string FermenterInfo,
    BrewStage Stage,
    DateTime StartedAt,
    DateTime? MovedToConditioningAt,
    DateTime? CompletedAt,
    int DaysElapsed,
    List<BrewReadingDto> Readings
);