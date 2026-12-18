using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Auth.ResendOtp;

public record ResendOtpCommand(string Email) : IRequest<Result<bool>>;