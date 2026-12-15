using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Users.DeactivateAccount;

public record DeactivateAccountCommand(string ConfirmationEmail) : IRequest<Result<bool>>;