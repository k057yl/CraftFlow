using CraftFlow.SharedKernel.Enums.Sanitation;

namespace CraftFlow.SharedKernel.Dtos.Sanitation;
public record FacilitySanitationStatusDto(
    SanitationTargetType TargetType,
    Guid TargetId,
    bool HasRule,
    DateTime? NextWashDueDate,
    bool IsUnderSanitation
);

public sealed record SanitationDetailsDto(
    Guid TargetId,
    SanitationTargetType TargetType,
    string TargetName,
    SanitationTriggerType? TriggerType,
    int? IntervalDays,
    int? MaxBatchCount,
    string? RequiredChemicals,
    FacilitySanitationZone FacilityZones,
    DateTime? LastWashedAt,
    string LastWashedByUserName,
    DateTime? NextWashDueDate,
    string StatusText,
    Guid? ActiveTaskId,
    bool IsUnderSanitation,
    List<SanitationLogItemDto> Logs
);

public sealed record SanitationLogDto(
    Guid Id,
    Guid TaskId,
    Guid PerformedByUserId,
    Guid VerifiedByUserId,
    DateTime StartedAt,
    DateTime CompletedAt,
    DateTime VerifiedAt,
    int DurationMinutes,
    string ChemicalsUsed,
    string? Notes,
    string? VerificationNotes,
    bool IsPassed
);

public sealed record SanitationLogItemDto(
    Guid Id,
    string PerformedByUserName,
    string VerifiedByUserName,
    DateTime CompletedAt,
    DateTime VerifiedAt,
    int DurationMinutes,
    string ChemicalsUsed,
    string? Notes,
    bool IsPassed
);