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
    string FermenterInfo,
    BrewStage Stage,
    DateTime StartedAt,
    DateTime? CompletedAt,
    int DaysElapsed,
    List<BrewReadingDto> Readings
);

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

public record ActiveBrewBatchSummaryDto(
    Guid Id,
    string BatchNumber,
    string RecipeName,
    decimal PlannedVolumeLiters,
    decimal? OriginalGravityPlato,
    decimal? CurrentGravityPlato,
    decimal? CalculatedAbv,
    decimal? CurrentPh,
    string FermenterInfo,
    BrewStage Stage,
    DateTime StartedAt,
    int TargetDurationMinutes,
    int ElapsedMinutes,
    int DaysElapsed,
    bool IsOverdue
);