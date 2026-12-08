using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Sanitation;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sanitation.GetFacilitiesSanitationStatus;

public class GetFacilitiesSanitationStatusHandler
    : IRequestHandler<GetFacilitiesSanitationStatusQuery, Result<List<FacilitySanitationStatusDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetFacilitiesSanitationStatusHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<FacilitySanitationStatusDto>>> Handle(
        GetFacilitiesSanitationStatusQuery request,
        CancellationToken cancellationToken)
    {
        var facilityTypes = new[] { SanitationTargetType.WAREHOUSE, SanitationTargetType.AGING_CHAMBER };

        var rules = await _dbContext.SanitationRules
            .AsNoTracking()
            .Where(r => facilityTypes.Contains(r.TargetType))
            .ToListAsync(cancellationToken);

        var openTasks = await _dbContext.SanitationTasks
            .AsNoTracking()
            .Where(t => facilityTypes.Contains(t.TargetType) &&
                        (t.Status == SanitationTaskStatus.PENDING || t.Status == SanitationTaskStatus.IN_PROGRESS))
            .ToListAsync(cancellationToken);

        var lastLogs = await _dbContext.SanitationLogs
            .AsNoTracking()
            .Where(l => facilityTypes.Contains(l.TargetType) && l.IsPassed)
            .GroupBy(l => new { l.TargetType, l.TargetId })
            .Select(g => new
            {
                g.Key.TargetType,
                g.Key.TargetId,
                LastVerifiedAt = g.Max(x => x.VerifiedAt)
            })
            .ToListAsync(cancellationToken);

        var targetKeys = rules.Select(r => (r.TargetType, r.TargetId))
            .Union(openTasks.Select(t => (t.TargetType, t.TargetId)))
            .Distinct();

        var result = new List<FacilitySanitationStatusDto>();

        foreach (var (targetType, targetId) in targetKeys)
        {
            var rule = rules.FirstOrDefault(r => r.TargetType == targetType && r.TargetId == targetId);
            var activeTask = openTasks
                .Where(t => t.TargetType == targetType && t.TargetId == targetId)
                .OrderBy(t => t.ScheduledAt)
                .FirstOrDefault();

            bool isUnderSanitation = activeTask?.Status == SanitationTaskStatus.IN_PROGRESS;
            DateTime? nextDue = activeTask?.ScheduledAt;

            if (!nextDue.HasValue && rule != null)
            {
                if (rule.TriggerType == SanitationTriggerType.SCHEDULED_DATE)
                {
                    nextDue = rule.NextScheduledAt;
                }
                else if (rule.TriggerType == SanitationTriggerType.INTERVAL_DAYS && rule.IntervalDays.HasValue)
                {
                    var lastLog = lastLogs.FirstOrDefault(l => l.TargetType == targetType && l.TargetId == targetId);
                    nextDue = (lastLog?.LastVerifiedAt ?? DateTime.UtcNow).AddDays(rule.IntervalDays.Value);
                }
            }

            result.Add(new FacilitySanitationStatusDto(
                TargetType: targetType,
                TargetId: targetId,
                HasRule: rule != null,
                NextWashDueDate: nextDue,
                IsUnderSanitation: isUnderSanitation
            ));
        }

        return Result.Success(result);
    }
}