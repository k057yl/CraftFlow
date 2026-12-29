using CraftFlow.Api.Core.Authorization;
using CraftFlow.Api.Core.Behaviors;
using CraftFlow.SharedKernel.Dtos.MRP;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Subscription;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.MRP.CreateProcurement;

public sealed record CreateProcurementFromMrpCommand(
    Guid WarehouseId,
    List<MrpSupplierOrderGroupDto> SupplierOrders
) : IRequest<Result<int>>, IRequirePermission, IRequirePlanFeature
{
    public AppPermission RequiredPermission => AppPermission.PROCUREMENT_RECEIVE;
    public PlanFeatures RequiredFeature => PlanFeatures.MRP_PLANNING;
}