using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Purchasing.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.ReceiveGoods;

public sealed class ReceiveGoodsHandler : IRequestHandler<ReceiveGoodsCommand, Result>
{
    private const string ERR_RAW_MATERIAL_NOT_FOUND = "RAW_MATERIAL_NOT_FOUND";

    private readonly AppDbContext _dbContext;

    public ReceiveGoodsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(ReceiveGoodsCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.Set<PurchaseOrder>()
            .Include(po => po.Items)
            .FirstOrDefaultAsync(po => po.Id == request.PurchaseOrderId, cancellationToken);

        if (order is null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Procurement.PURCHASE_ORDER_NOT_FOUND));
        }

        var supplier = await _dbContext.Suppliers
            .FirstOrDefaultAsync(s => s.Id == order.SupplierId, cancellationToken);

        if (supplier is null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Procurement.SUPPLIER_NOT_FOUND));
        }

        var validationResult = supplier.ValidateProcurementAllowed(order.TotalAmount);
        if (validationResult.IsFailure)
        {
            return validationResult;
        }

        var rawMaterialIds = order.Items.Select(i => i.RawMaterialId).ToList();
        var rawMaterials = await _dbContext.RawMaterials
            .AsNoTracking()
            .Where(rm => rawMaterialIds.Contains(rm.Id))
            .ToDictionaryAsync(rm => rm.Id, cancellationToken);

        order.MarkAsReceived();
        supplier.RegisterReceipt(order.TotalAmount);

        foreach (var item in order.Items)
        {
            if (!rawMaterials.TryGetValue(item.RawMaterialId, out var rawMaterial))
            {
                return Result.Failure(Error.NotFound(ERR_RAW_MATERIAL_NOT_FOUND));
            }

            var batchNumber = string.Format(
                DomainConstants.Numbering.LOT_NUMBER_FORMAT,
                DateTime.UtcNow,
                order.Id.ToString()[..4].ToUpperInvariant()
            );

            var stockLot = StockLot.Create(
                warehouseId: order.WarehouseId,
                itemId: item.RawMaterialId,
                unitOfMeasureId: rawMaterial.UnitOfMeasureId,
                initialQuantity: item.Quantity,
                unitsCount: 1,
                unitPrice: item.UnitPrice,
                batchNumber: batchNumber,
                supplierId: order.SupplierId,
                tenantId: order.TenantId
            );

            await _dbContext.Set<StockLot>().AddAsync(stockLot, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}