using CraftFlow.SharedKernel.Constants;
using FluentValidation;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.UpdateCustomer;

public sealed class UpdateCustomerValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.General.VALUE_REQUIRED);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.ContactPerson)
            .MaximumLength(150)
            .When(x => !string.IsNullOrWhiteSpace(x.ContactPerson));

        RuleFor(x => x.Phone)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.Email)
            .EmailAddress()
            .MaximumLength(150)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.LegalName)
            .MaximumLength(250)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalName));

        RuleFor(x => x.TaxId)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.TaxId));

        RuleFor(x => x.DeliveryAddress)
            .MaximumLength(500)
            .When(x => !string.IsNullOrWhiteSpace(x.DeliveryAddress));

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));

        RuleFor(x => x.PersonalDiscountPercentage)
            .InclusiveBetween(0m, 100m)
            .WithErrorCode(ErrorCodes.General.VALIDATION_ERROR);

        RuleFor(x => x.PersonalDiscountPercentage)
            .InclusiveBetween(0m, 100m)
            .WithErrorCode(ErrorCodes.General.VALIDATION_ERROR);

        RuleFor(x => x.Tier)
            .IsInEnum()
            .When(x => x.Tier.HasValue);

        RuleFor(x => x.Channel)
            .IsInEnum()
            .When(x => x.Channel.HasValue);

        RuleFor(x => x.PaymentTerms)
            .IsInEnum()
            .When(x => x.PaymentTerms.HasValue);
    }
}