using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.GetPlans;

public class GetSubscriptionPlansHandler : IRequestHandler<GetSubscriptionPlansQuery, Result<List<SubscriptionPlanDto>>>
{
    private readonly AppDbContext _dbContext;

    public GetSubscriptionPlansHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<SubscriptionPlanDto>>> Handle(GetSubscriptionPlansQuery request, CancellationToken cancellationToken)
    {
        var plans = await _dbContext.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.TargetModule)
            .ThenBy(p => p.Code)
            .Select(p => new SubscriptionPlanDto(p.Id, p.Code, p.Name))
            .ToListAsync(cancellationToken);

        return Result.Success(plans);
    }
}