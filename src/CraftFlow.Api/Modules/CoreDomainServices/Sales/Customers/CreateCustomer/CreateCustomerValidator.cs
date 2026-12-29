using FluentValidation;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sales.Customers.CreateCustomer;

public class CreateCustomerValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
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

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));

        RuleFor(x => x.PersonalDiscountPercentage)
            .InclusiveBetween(0m, 100m);

        RuleFor(x => x.Tier)
            .IsInEnum();

        RuleFor(x => x.Channel)
            .IsInEnum();

        RuleFor(x => x.PaymentTerms)
            .IsInEnum();
    }
}