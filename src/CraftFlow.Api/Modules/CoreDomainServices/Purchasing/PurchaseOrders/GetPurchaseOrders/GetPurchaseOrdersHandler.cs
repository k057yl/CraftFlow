using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Dtos.Purchasing;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Purchasing.PurchaseOrders.GetPurchaseOrders;

public sealed class GetPurchaseOrdersHandler : IRequestHandler<GetPurchaseOrdersQuery, Result<List<PurchaseOrderDto>>>
{
    private const string UNKNOWN_NAME_PLACEHOLDER = "—";

    private readonly AppDbContext _dbContext;

    public GetPurchaseOrdersHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<List<PurchaseOrderDto>>> Handle(GetPurchaseOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Items)
            .OrderByDescending(po => po.CreatedAt)
            .ToListAsync(cancellationToken);

        var supplierIds = orders.Select(o => o.SupplierId).Distinct().ToList();
        var warehouseIds = orders.Select(o => o.WarehouseId).Distinct().ToList();
        var materialIds = orders.SelectMany(o => o.Items.Select(i => i.RawMaterialId)).Distinct().ToList();

        var suppliers = await _dbContext.Suppliers
            .AsNoTracking()
            .Where(s => supplierIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        var warehouses = await _dbContext.Warehouses
            .AsNoTracking()
            .Where(w => warehouseIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, w => w.Name, cancellationToken);

        var materials = await _dbContext.RawMaterials
            .AsNoTracking()
            .Include(rm => rm.UnitOfMeasure)
            .Where(rm => materialIds.Contains(rm.Id))
            .ToDictionaryAsync(rm => rm.Id, cancellationToken);

        var result = orders.Select(o => new PurchaseOrderDto(
            o.Id,
            o.SupplierId,
            suppliers.GetValueOrDefault(o.SupplierId, UNKNOWN_NAME_PLACEHOLDER),
            o.WarehouseId,
            warehouses.GetValueOrDefault(o.WarehouseId, UNKNOWN_NAME_PLACEHOLDER),
            o.Status.ToString(),
            o.TotalAmount,
            o.CreatedAt,
            o.Items.Select(i =>
            {
                materials.TryGetValue(i.RawMaterialId, out var rm);
                return new PurchaseOrderItemDto(
                    i.Id,
                    i.RawMaterialId,
                    rm?.Name ?? UNKNOWN_NAME_PLACEHOLDER,
                    rm?.UnitOfMeasure?.Code ?? string.Empty,
                    i.Quantity,
                    i.UnitPrice,
                    i.Quantity * i.UnitPrice
                );
            }).ToList()
        )).ToList();

        return Result.Success(result);
    }
}