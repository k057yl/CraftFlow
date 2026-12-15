using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Accounts;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.GetTenantUsers;

public sealed record GetTenantUsersQuery : IRequest<Result<List<TenantUserDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.USERS_MANAGE;
}