using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.Accounts;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Organizations.GetOrganizations;

public record GetOrganizationsQuery : IRequest<Result<List<OrganizationAdminDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.SYSTEM_ADMIN;
}