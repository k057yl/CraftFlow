using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.GetPlans;

public record GetSubscriptionPlansQuery(Guid? OrganizationId = null) : IRequest<Result<List<SubscriptionPlanDto>>>;