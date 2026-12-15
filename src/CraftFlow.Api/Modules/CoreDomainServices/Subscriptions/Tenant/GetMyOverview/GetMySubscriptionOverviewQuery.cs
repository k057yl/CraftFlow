using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.GetMyOverview;

public record GetMySubscriptionOverviewQuery : IRequest<Result<MySubscriptionOverviewDto>>;