using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Catalog.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.TransferToAging;

public sealed class TransferToAgingHandler : IRequestHandler<TransferToAgingCommand, Result<Guid>>
{
    private readonly AppDbContext _dbContext;

    public TransferToAgingHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<Guid>> Handle(TransferToAgingCommand request, CancellationToken cancellationToken)
    {
        var batch = await _dbContext.Set<CheeseBatch>()
            .FirstOrDefaultAsync(b => b.Id == request.ProductionBatchId, cancellationToken);

        if (batch is null)
        {
            return Result.Failure<Guid>(Error.NotFound("BATCH_NOT_FOUND"));
        }

        var product = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.UnitOfMeasure)
            .FirstOrDefaultAsync(p => p.Id == batch.TargetProductId, cancellationToken);

        if (product is null || product.UnitOfMeasure is null)
        {
            return Result.Failure<Guid>(Error.NotFound("PRODUCT_OR_UOM_NOT_FOUND"));
        }

        var finalLotNumber = !string.IsNullOrWhiteSpace(request.CustomBatchNumber)
            ? request.CustomBatchNumber.Trim()
            : (!string.IsNullOrWhiteSpace(batch.Name)
                ? batch.Name
                : string.Format(DomainConstants.Numbering.LOT_NUMBER_FORMAT, DateTime.UtcNow, batch.Id.ToString()[..4].ToUpperInvariant()));

        var savedWeights = batch.GetHeadWeights();

        var initialQuantity = savedWeights.Count > 0
            ? savedWeights.Sum()
            : (batch.ActualOutputQuantity > 0 ? batch.ActualOutputQuantity : batch.PlannedOutputQuantity);

        int unitsCount = savedWeights.Count > 0
            ? savedWeights.Count
            : (request.UnitsCount > 0 ? request.UnitsCount : 1);

        if (savedWeights.Count == 0 && product.UnitOfMeasure.Type == UnitType.Piece)
        {
            unitsCount = (int)Math.Max(1, Math.Round(initialQuantity));
        }

        var agingLot = CheeseAgingLot.Create(
            batch.Id,
            batch.TargetProductId,
            request.AgingChamberId,
            finalLotNumber,
            initialQuantity,
            unitsCount,
            request.MinAgingDays,
            request.StorageLocationId,
            savedWeights.Count > 0 ? savedWeights : null
        );

        batch.MarkAsTransferredToAging();

        await _dbContext.Set<CheeseAgingLot>().AddAsync(agingLot, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(agingLot.Id);
    }
}