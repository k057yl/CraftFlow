using CraftFlow.SharedKernel.Constants;
using FluentValidation;

namespace CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Aging.DiscardBrewAgingItems;

public sealed class DiscardBrewAgingItemsValidator : AbstractValidator<DiscardBrewAgingItemsCommand>
{
    private const int MAX_REASON_LENGTH = 500;

    public DiscardBrewAgingItemsValidator()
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