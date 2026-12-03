using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Inventory.StorageLocations.CreateStorageLocation;

public class CreateStorageLocationHandler : IRequestHandler<CreateStorageLocationCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CreateStorageLocationHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(CreateStorageLocationCommand request, CancellationToken cancellationToken)
    {
        var storageLocation = StorageLocation.Create(
            _tenantContext.TenantId,
            request.Name,
            request.LocationType,
            request.WarehouseId,
            request.ChamberId,
            request.Capacity,
            request.UnitOfMeasure
        );

        _dbContext.StorageLocations.Add(storageLocation);

        var defaultRule = SanitationRule.Create(
            _tenantContext.TenantId,
            SanitationTargetType.STORAGE_LOCATION,
            storageLocation.Id,
            SanitationTriggerType.BATCH_COUNT,
            requiredChemicals: DomainConstants.Sanitation.DEFAULT_CHEMICALS_CODE,
            maxBatchCount: storageLocation.WashCycleBatchInterval,
            intervalDays: DomainConstants.Sanitation.DEFAULT_INTERVAL_DAYS
        );

        _dbContext.SanitationRules.Add(defaultRule);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(storageLocation.Id);
    }
}