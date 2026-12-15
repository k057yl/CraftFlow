using CraftFlow.SharedKernel.Dtos.Accounts;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Auth.LoginUser;
    public record LoginUserCommand(string Email, string Password, bool RememberMe = false) : IRequest<Result<LoginResponseDto>>;