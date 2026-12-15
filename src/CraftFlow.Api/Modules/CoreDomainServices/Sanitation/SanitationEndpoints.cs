using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.GetFacilitiesSanitationStatus;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Rules.CreateSanitationRule;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.CancelSanitationTask;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.CompleteSanitationTask;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.GetSanitationDetails;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.PerformAdHocSanitation;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.StartNewSanitationTask;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.StartSanitationTask;
using CraftFlow.Api.Modules.CoreDomainServices.Sanitation.Tasks.VerifySanitationTask;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Enums.Sanitation;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sanitation;

public static class SanitationEndpoints
{
    private const string MODULE_TAG = "Sanitation";
    private const string FACILITIES_STATUS_ROUTE = "api/sanitation/facilities-status";
    private const string SEGMENT_START = "/start";
    private const string SEGMENT_COMPLETE = "/complete";
    private const string SEGMENT_CANCEL = "/cancel";
    private const string SEGMENT_AD_HOC = "/ad-hoc";
    private const string SEGMENT_START_NEW = "/start-new";

    public static void MapSanitationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        group.MapPost(ApiEndpoints.Sanitation.RULES, async (CreateSanitationRuleCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Sanitation.WAREHOUSE_DETAILS, async (SanitationTargetType targetType, Guid targetId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSanitationDetailsQuery(targetType, targetId), ct)).ToHttpResult());

        group.MapGet(FACILITIES_STATUS_ROUTE, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetFacilitiesSanitationStatusQuery(), ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Sanitation.TASKS}{SEGMENT_START}", async (StartSanitationTaskCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Sanitation.TASKS}{SEGMENT_COMPLETE}", async (CompleteSanitationTaskCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Sanitation.TASKS_VERIFY, async (VerifySanitationTaskCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Sanitation.TASKS}{SEGMENT_CANCEL}", async (CancelSanitationTaskCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Sanitation.TASKS}{SEGMENT_AD_HOC}", async (PerformAdHocSanitationCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost($"{ApiEndpoints.Sanitation.TASKS}{SEGMENT_START_NEW}", async (StartNewSanitationTaskCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());
    }
}