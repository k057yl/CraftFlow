using CraftFlow.Api.Core.Infrastructure.Notifications.Email;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CraftFlow.Api.Modules.CoreDomainServices.Accounts.Auth.ResendOtp;

public class ResendOtpHandler : IRequestHandler<ResendOtpCommand, Result<bool>>
{
    private const int OTP_EXPIRATION_MINUTES = 5;

    private readonly AppDbContext _dbContext;
    private readonly IEmailService _emailService;

    public ResendOtpHandler(AppDbContext dbContext, IEmailService emailService)
    {
        _dbContext = dbContext;
        _emailService = emailService;
    }

    public async Task<Result<bool>> Handle(ResendOtpCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return Result.Failure<bool>(Error.NotFound(ErrorCodes.Auth.USER_NOT_FOUND));
        }

        if (user.IsActive)
        {
            return Result.Failure<bool>(Error.Validation(ErrorCodes.Auth.ALREADY_ACTIVATED));
        }

        var rawOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var otpHash = BCrypt.Net.BCrypt.HashPassword(rawOtpCode);

        user.SetOtpCode(otpHash, DateTime.UtcNow.AddMinutes(OTP_EXPIRATION_MINUTES));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _emailService.SendOtpCodeAsync(user.Email, rawOtpCode);

        return Result.Success(true);
    }
}