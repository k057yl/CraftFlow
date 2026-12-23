using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Inventory.StockLots.GetStockLots;

public record GetStockLotsQuery(
    Guid? WarehouseId = null,
    Guid? SupplierId = null,
    bool? OnlyExpiringSoon = null,
    bool? OnlyExpired = null,
    string? SortBy = null,
    bool? OnlySellableProducts = null,
    bool? OnlySemiFinishedProducts = null
) : IRequest<Result<List<StockLotDto>>>;