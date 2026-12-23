using CraftFlow.SharedKernel.Constants;
using FluentValidation;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Aging.DiscardMeatAgingItems;

public sealed class DiscardMeatAgingItemsValidator : AbstractValidator<DiscardMeatAgingItemsCommand>
{
    private const int MAX_REASON_LENGTH = 500;

    public DiscardMeatAgingItemsValidator()
    {
        RuleFor(x => x.LotId)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.General.VALUE_REQUIRED);

        RuleFor(x => x.Request)
            .NotNull()
            .WithErrorCode(ErrorCodes.General.VALUE_REQUIRED);

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.ItemIds)
                .NotEmpty()
                .WithErrorCode(ErrorCodes.General.VALUE_REQUIRED);

            RuleFor(x => x.Request.Reason)
                .NotEmpty()
                .MaximumLength(MAX_REASON_LENGTH)
                .WithErrorCode(ErrorCodes.General.VALUE_REQUIRED);
        });
    }
}