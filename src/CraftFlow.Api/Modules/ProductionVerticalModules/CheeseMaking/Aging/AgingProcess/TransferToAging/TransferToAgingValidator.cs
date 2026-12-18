using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Aging.AgingProcess.TransferToAging;

public class TransferToAgingValidator : AbstractValidator<TransferToAgingCommand>
{
    public TransferToAgingValidator(AppDbContext dbContext)
    {
        RuleFor(x => x.ProductionBatchId)
            .MustAsync(async (batchId, ct) => await dbContext.CheeseBatches.AnyAsync(b => b.Id == batchId, ct))
            .WithErrorCode(ErrorCodes.Production.BATCH_NOT_FOUND);

        RuleFor(x => x.AgingChamberId)
            .MustAsync(async (chamberId, ct) => await dbContext.CheeseAgingChambers.AnyAsync(c => c.Id == chamberId, ct))
            .WithErrorCode(ErrorCodes.CheeseMaking.AGING_CHAMBER_NOT_FOUND);
    }
}