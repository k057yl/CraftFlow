using CraftFlow.Api.Core.Authorization;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.MRP.CalculateBatchRequirements;

public record CalculateBatchRequirementsQuery(
    Guid RecipeId,
    Guid WarehouseId,
    decimal PlannedQty
) : IRequest<Result<List<RequirementItemDto>>>, IRequirePermission
{
    public AppPermission RequiredPermission => AppPermission.PRODUCTION_VIEW;
}