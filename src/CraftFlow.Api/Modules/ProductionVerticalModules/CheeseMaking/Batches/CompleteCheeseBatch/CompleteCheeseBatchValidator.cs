using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Batches.CompleteCheeseBatch;

public class CompleteCheeseBatchValidator : AbstractValidator<CompleteCheeseBatchCommand>
{
    public CompleteCheeseBatchValidator(AppDbContext dbContext)
    {
        RuleFor(x => x.BatchId)
            .NotEmpty()
            .MustAsync(async (batchId, ct) =>
                await dbContext.CheeseBatches.AnyAsync(b => b.Id == batchId, ct))
            .WithErrorCode(ErrorCodes.Production.BATCH_NOT_FOUND);

        RuleFor(x => x.ActualOutputQuantity)
            .GreaterThan(0);

        RuleFor(x => x.AgingChamberId)
            .MustAsync(async (chamberId, ct) =>
            {
                if (!chamberId.HasValue) return true;
                return await dbContext.CheeseAgingChambers.AnyAsync(c => c.Id == chamberId.Value, ct);
            })
            .WithErrorCode(ErrorCodes.CheeseMaking.AGING_CHAMBER_NOT_FOUND);
    }
}