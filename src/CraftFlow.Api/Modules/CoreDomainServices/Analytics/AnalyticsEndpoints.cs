using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Analytics.GetAuditLogs;
using CraftFlow.Api.Modules.CoreDomainServices.Analytics.GetDashboardSummary;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Analytics;

public static class AnalyticsEndpoints
{
    public static void MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("")
            .WithTags("Analytics")
            .RequireAuthorization();

        group.MapGet(ApiEndpoints.Analytics.DASHBOARD, async (
            DateTime? fromDate,
            DateTime? toDate,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(new GetDashboardSummaryQuery(fromDate, toDate), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Analytics.AUDIT_LOGS, async (
            [AsParameters] GetAuditLogsQuery query,
            ISender sender,
            CancellationToken ct) =>
            (await sender.Send(query, ct)).ToHttpResult());
    }
}