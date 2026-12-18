using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.CreateMeatAgingChamber;

public sealed class CreateMeatAgingChamberHandler : IRequestHandler<CreateMeatAgingChamberCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CreateMeatAgingChamberHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<Guid>> Handle(
        CreateMeatAgingChamberCommand command,
        CancellationToken cancellationToken)
    {
        var req = command.Request;
        if (string.IsNullOrWhiteSpace(req.Name))
            return Result.Failure<Guid>(ErrorCodes.MeatProcessing.AGING_CHAMBER_NAME_REQUIRED);

        var chamber = MeatAgingChamber.Create(
            _tenantContext.TenantId,
            req.Name,
            req.TargetTemperature,
            req.TargetHumidity);

        _dbContext.MeatAgingChambers.Add(chamber);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(chamber.Id);
    }
}