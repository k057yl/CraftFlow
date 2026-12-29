using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.MRP.CreateProcurement;

public sealed class CreateProcurementFromMrpHandler : IRequestHandler<CreateProcurementFromMrpCommand, Result<int>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CreateProcurementFromMrpHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<int>> Handle(CreateProcurementFromMrpCommand request, CancellationToken cancellationToken)
    {
        if (request.WarehouseId == Guid.Empty || request.SupplierOrders == null || request.SupplierOrders.Count == 0)
        {
            return Result.Failure<int>(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));
        }

        var createdOrdersCount = 0;

        foreach (var group in request.SupplierOrders.Where(g => g.SupplierId != Guid.Empty))
        {
            var validItems = group.Items.Where(i => i.RawMaterialId != Guid.Empty && i.Quantity > 0m).ToList();
            if (validItems.Count == 0) continue;

            var purchaseOrder = PurchaseOrder.Create(_tenantContext.TenantId, group.SupplierId, request.WarehouseId);

            foreach (var item in validItems)
            {
                purchaseOrder.AddItem(item.RawMaterialId, item.Quantity, Math.Max(0m, item.UnitPrice));
            }

            _dbContext.PurchaseOrders.Add(purchaseOrder);
            createdOrdersCount++;
        }

        if (createdOrdersCount == 0)
        {
            return Result.Failure<int>(Error.Validation(ErrorCodes.General.VALUE_REQUIRED));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(createdOrdersCount);
    }
}