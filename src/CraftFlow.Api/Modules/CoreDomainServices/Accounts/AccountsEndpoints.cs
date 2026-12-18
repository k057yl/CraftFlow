using CraftFlow.Api.Core.Extensions;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Auth.LoginUser;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Auth.VerifyOtp;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Organizations.GetOrganizations;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Organizations.RegisterOrganization;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Organizations.ToggleOrganizationStatus;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.CreateTenantUser;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.DeleteAccount;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.GetTenantUsers;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.GetUsersLookup;
using CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.ToggleUserStatus;
using CraftFlow.SharedKernel.Constants.Endpoints;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts;

public static class AccountsEndpoints
{
    private const string MODULE_TAG = "Accounts";
    private const string TOGGLE_STATUS_SEGMENT = "/{id:guid}/toggle-status";
    private const string LOOKUP_SEGMENT = "/lookup";

    public static void MapAccountsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .WithTags(MODULE_TAG);

        // --- PUBLIC ENDPOINTS (No Auth) ---
        group.MapPost(ApiEndpoints.Accounts.REGISTER, async (RegisterOrganizationCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Accounts.LOGIN, async (LoginUserCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Accounts.VERIFY_OTP, async (VerifyOtpCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        group.MapPost(ApiEndpoints.Accounts.RESEND_OTP, async (Auth.ResendOtp.ResendOtpCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        // --- AUTHORIZED ENDPOINTS ---
        var authGroup = group.MapGroup(string.Empty).RequireAuthorization();

        // Account Self-Management
        authGroup.MapPost(ApiEndpoints.Accounts.DELETE_ACCOUNT_CONFIRM, async (DeleteAccountCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        // Tenant Users Management (USERS_MANAGE)
        authGroup.MapPost(ApiEndpoints.Accounts.USERS, async (CreateTenantUserCommand command, ISender sender, CancellationToken ct) =>
            (await sender.Send(command, ct)).ToHttpResult());

        authGroup.MapGet(ApiEndpoints.Accounts.USERS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetTenantUsersQuery(), ct)).ToHttpResult());

        authGroup.MapPost($"{ApiEndpoints.Accounts.USERS}{TOGGLE_STATUS_SEGMENT}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new ToggleUserStatusCommand(id), ct)).ToHttpResult());

        authGroup.MapGet($"{ApiEndpoints.Accounts.USERS}{LOOKUP_SEGMENT}", async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetUsersLookupQuery(), ct)).ToHttpResult());

        // Platform Administration
        authGroup.MapGet(ApiEndpoints.Accounts.ORGANIZATIONS, async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetOrganizationsQuery(), ct)).ToHttpResult());

        authGroup.MapPost(ApiEndpoints.Accounts.ORGANIZATION_TOGGLE_STATUS, async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new ToggleOrganizationStatusCommand(id), ct)).ToHttpResult());
    }
}