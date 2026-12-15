namespace CraftFlow.SharedKernel.Dtos.CheeseMaking;

public sealed record ActiveBatchSummaryDto(
    Guid Id,
    string BatchName,
    string RecipeName,
    decimal PlannedOutputQuantity,
    DateTime? StartedAt,
    DateTime? ScheduledAt,
    int TargetDurationMinutes,
    int ElapsedMinutes,
    bool IsOverdue,
    string State
);