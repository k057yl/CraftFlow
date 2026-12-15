using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.ApproveInvoice;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.GetPendingInvoices;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.GetSubscriptionPayments;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.ManageSubscription;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.RejectInvoice;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.ConfirmPayment;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.GetMyOverview;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.GetPlans;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Tenant.RequestInvoice;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions;

public static class SubscriptionsEndpoints
{
    private const string MODULE_TAG = "Subscriptions";

    public static void MapSubscriptionsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG)
            .RequireAuthorization();

        // --- TENANT SUBSCRIPTIONS & INVOICES ---
        group.MapGet(ApiEndpoints.Subscriptions.PLANS, async (Guid? organizationId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSubscriptionPlansQuery(organizationId), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Subscriptions.MY_SUBSCRIPTIONS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetMySubscriptionOverviewQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Subscriptions.REQUEST_INVOICE, async (RequestSubscriptionInvoiceCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Subscriptions.TEST_CONFIRM, async (ConfirmSubscriptionPaymentCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        // --- PLATFORM ADMINISTRATION ---
        group.MapGet(ApiEndpoints.Subscriptions.PENDING_INVOICES, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetPendingInvoicesQuery(), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Subscriptions.APPROVE_INVOICE, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new ApproveInvoiceCommand(id), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Subscriptions.REJECT_INVOICE, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new RejectInvoiceCommand(id), ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Subscriptions.ORGANIZATION_MANAGE, async (Guid id, ManageSubscriptionRequest req, ISender sender, CancellationToken ct) =>
            (await sender.Send(new ManageSubscriptionCommand(id, req.PlanCode, req.AddDays, req.IsActive), ct)).ToHttpResult());

        group.MapGet(ApiEndpoints.Subscriptions.ORGANIZATION_PAYMENTS, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetSubscriptionPaymentsQuery(id), ct)).ToHttpResult());
    }
}