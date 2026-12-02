using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.StartNewSanitationTask;

public sealed class StartNewSanitationTaskCommandHandler : IRequestHandler<StartNewSanitationTaskCommand, Result<Guid>>
{
    private readonly AppDbContext _context;
    private readonly ITenantContext _tenantContext;

    public StartNewSanitationTaskCommandHandler(AppDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(StartNewSanitationTaskCommand request, CancellationToken cancellationToken)
    {
        if (!_tenantContext.IsResolved || _tenantContext.TenantId == Guid.Empty)
            return Result.Failure<Guid>(ErrorCodes.Auth.UNAUTHORIZED);

        var performerId = request.PerformerUserId.HasValue && request.PerformerUserId.Value != Guid.Empty
            ? request.PerformerUserId.Value
            : _tenantContext.UserId;

        var rule = await _context.SanitationRules
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.TargetType == request.TargetType && r.TargetId == request.TargetId, cancellationToken);

        if (request.TargetType == SanitationTargetType.STORAGE_LOCATION)
        {
            var location = await _context.StorageLocations
                .FirstOrDefaultAsync(l => l.Id == request.TargetId, cancellationToken);

            if (location != null)
            {
                bool isShelfOrRack = location.LocationType == StorageLocationType.RACK_SHELF;

                if (!isShelfOrRack && location.IsOccupied)
                    return Result.Failure<Guid>(Error.Validation(ErrorCodes.Inventory.LOCATION_HAS_VOLUME));

                if (!isShelfOrRack)
                    location.StartSanitation();
            }
        }

        var now = DateTime.UtcNow;
        var task = SanitationTask.Create(
            _tenantContext.TenantId,
            request.TargetType,
            request.TargetId,
            now,
            rule?.Id,
            rule?.FacilityZones ?? FacilitySanitationZone.NONE);

        task.Start(performerId, now, request.Notes);
        _context.SanitationTasks.Add(task);

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success(task.Id);
    }
}