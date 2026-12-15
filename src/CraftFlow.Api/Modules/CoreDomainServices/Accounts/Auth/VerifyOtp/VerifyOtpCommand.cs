using CraftFlow.SharedKernel.Dtos.Accounts;
using CraftFlow.SharedKernel.Result;
using CraftFlow.SharedKernel.Security;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Auth.VerifyOtp;

public record VerifyOtpCommand(
    string Email,
    [property: SkipSanitization] string OtpCode,
    bool RememberMe = false
) : IRequest<Result<LoginResponseDto>>;