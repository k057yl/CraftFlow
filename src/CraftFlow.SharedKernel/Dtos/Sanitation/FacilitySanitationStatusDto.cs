using CraftFlow.SharedKernel.Enums.Sanitation;

namespace CraftFlow.SharedKernel.Dtos.Sanitation;

public record FacilitySanitationStatusDto(
    SanitationTargetType TargetType,
    Guid TargetId,
    bool HasRule,
    DateTime? NextWashDueDate,
    bool IsUnderSanitation
);