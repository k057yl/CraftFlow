using CraftFlow.SharedKernel.Constants;
using FluentValidation;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Organizations.ToggleOrganizationStatus;

public sealed class ToggleOrganizationStatusValidator : AbstractValidator<ToggleOrganizationStatusCommand>
{
    public ToggleOrganizationStatusValidator()
    {
        RuleFor(x => x.OrganizationId)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.General.VALUE_REQUIRED);
    }
}