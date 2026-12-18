using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Sanitation;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.GetSanitationDetails;

public sealed class GetSanitationDetailsQueryHandler : IRequestHandler<GetSanitationDetailsQuery, Result<SanitationDetailsDto>>
{
    private readonly AppDbContext _context;

    public GetSanitationDetailsQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Result<SanitationDetailsDto>> Handle(GetSanitationDetailsQuery request, CancellationToken cancellationToken)
    {
        string targetName = DomainConstants.Sanitation.TARGET_DEFAULT;
        DateTime? lastWashedAt = null;
        DateTime? nextWashDueDate = null;

        if (request.TargetType == SanitationTargetType.STORAGE_LOCATION)
        {
            var loc = await _context.StorageLocations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.TargetId, cancellationToken);
            if (loc == null) return Result.Failure<SanitationDetailsDto>(Error.NotFound(ErrorCodes.General.NOT_FOUND));
            targetName = loc.Name;
            lastWashedAt = loc.LastWashedAt;
            nextWashDueDate = loc.NextWashDueDate;
        }
        else if (request.TargetType == SanitationTargetType.WAREHOUSE)
        {
            var wh = await _context.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == request.TargetId, cancellationToken);
            if (wh == null) return Result.Failure<SanitationDetailsDto>(Error.NotFound(ErrorCodes.General.NOT_FOUND));
            targetName = wh.Name;
        }
        else if (request.TargetType == SanitationTargetType.AGING_CHAMBER)
        {
            var ch = await _context.CheeseAgingChambers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.TargetId, cancellationToken);
            if (ch == null) return Result.Failure<SanitationDetailsDto>(Error.NotFound(ErrorCodes.General.NOT_FOUND));
            targetName = ch.Name;
        }

        var activeTask = await _context.SanitationTasks.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TargetType == request.TargetType
                                   && t.TargetId == request.TargetId
                                   && t.Status == SanitationTaskStatus.IN_PROGRESS, cancellationToken);

        Guid? activeTaskId = activeTask?.Id;
        bool isUnderSanitation = activeTask != null;

        var rule = await _context.SanitationRules.AsNoTracking()
            .FirstOrDefaultAsync(r => r.TargetType == request.TargetType && r.TargetId == request.TargetId, cancellationToken);

        var rawLogs = await _context.SanitationLogs.AsNoTracking()
            .Where(l => l.TargetType == request.TargetType && l.TargetId == request.TargetId)
            .OrderByDescending(l => l.CompletedAt)
            .ToListAsync(cancellationToken);

        var userIds = rawLogs.Select(l => l.PerformedByUserId)
            .Concat(rawLogs.Select(l => l.VerifiedByUserId))
            .Distinct();

        var users = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);

        var logDtos = rawLogs.Select(l => new SanitationLogItemDto(
            l.Id,
            users.TryGetValue(l.PerformedByUserId, out var pName) ? pName : DomainConstants.Sanitation.ROLE_PERFORMER,
            users.TryGetValue(l.VerifiedByUserId, out var vName) ? vName : DomainConstants.Sanitation.ROLE_VERIFIER,
            l.CompletedAt,
            l.VerifiedAt,
            l.DurationMinutes,
            l.ChemicalsUsed,
            l.Notes,
            l.IsPassed
        )).ToList();

        var lastLog = logDtos.FirstOrDefault();
        string lastWashedByUserName = lastLog?.PerformedByUserName ?? DomainConstants.Inventory.EMPTY_PLACEHOLDER;

        if (lastWashedByUserName == DomainConstants.Inventory.EMPTY_PLACEHOLDER)
        {
            var lastCompletedTask = await _context.SanitationTasks.AsNoTracking()
                .Where(t => t.TargetType == request.TargetType
                         && t.TargetId == request.TargetId
                         && (t.Status == SanitationTaskStatus.COMPLETED || t.Status == SanitationTaskStatus.VERIFIED))
                .OrderByDescending(t => t.CompletedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (lastCompletedTask?.PerformedByUserId != null)
            {
                var userName = await _context.Users.AsNoTracking()
                    .Where(u => u.Id == lastCompletedTask.PerformedByUserId.Value)
                    .Select(u => u.FullName)
                    .FirstOrDefaultAsync(cancellationToken);

                if (!string.IsNullOrEmpty(userName))
                {
                    lastWashedByUserName = userName;
                }
            }
        }

        lastWashedAt ??= lastLog?.CompletedAt;

        if (!nextWashDueDate.HasValue && rule?.IntervalDays.HasValue == true && lastWashedAt.HasValue)
        {
            nextWashDueDate = lastWashedAt.Value.AddDays(rule.IntervalDays.Value);
        }

        string statusCode = isUnderSanitation
            ? DomainConstants.Sanitation.STATUS_IN_PROGRESS
            : DomainConstants.Sanitation.STATUS_OK;

        if (!isUnderSanitation && nextWashDueDate.HasValue)
        {
            if (nextWashDueDate.Value < DateTime.UtcNow)
                statusCode = DomainConstants.Sanitation.STATUS_OVERDUE;
            else if ((nextWashDueDate.Value - DateTime.UtcNow).TotalDays <= DomainConstants.Sanitation.DUE_SOON_THRESHOLD_DAYS)
                statusCode = DomainConstants.Sanitation.STATUS_DUE_SOON;
        }

        var facilityZones = rule?.FacilityZones
            ?? activeTask?.FacilityZones
            ?? FacilitySanitationZone.NONE;

        var dto = new SanitationDetailsDto(
            request.TargetId,
            request.TargetType,
            targetName,
            rule?.TriggerType,
            rule?.IntervalDays,
            rule?.MaxBatchCount,
            rule?.RequiredChemicals,
            facilityZones,
            lastWashedAt,
            lastWashedByUserName,
            nextWashDueDate,
            statusCode,
            activeTaskId,
            isUnderSanitation,
            logDtos
        );

        return Result.Success(dto);
    }
}