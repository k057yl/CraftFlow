using CraftFlow.Api.Core.Infrastructure.Notifications.Email;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Identity.Domain;
using CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Domain;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Organizations.RegisterOrganization;

public class RegisterOrganizationHandler : IRequestHandler<RegisterOrganizationCommand, Result<Guid>>
{
    private const int OTP_EXPIRATION_MINUTES = 10;

    private readonly AppDbContext _dbContext;
    private readonly IEmailService _emailService;

    public RegisterOrganizationHandler(AppDbContext dbContext, IEmailService emailService)
    {
        _dbContext = dbContext;
        _emailService = emailService;
    }

    public async Task<Result<Guid>> Handle(RegisterOrganizationCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.OwnerEmail.Trim().ToLowerInvariant();

        var existingUser = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (existingUser != null)
        {
            return Result.Failure<Guid>(Error.Validation(ErrorCodes.Auth.USER_ALREADY_EXISTS));
        }

        var freePlans = await _dbContext.SubscriptionPlans
            .Where(p => p.Code.EndsWith(DomainConstants.Billing.FREE_PLAN_SUFFIX))
            .ToListAsync(cancellationToken);

        if (freePlans.Count == 0)
        {
            return Result.Failure<Guid>(Error.NotFound(ErrorCodes.Saas.PLAN_NOT_FOUND));
        }

        var organization = Organization.Create(request.CompanyName);
        _dbContext.Organizations.Add(organization);

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.OwnerPassword);
        var ownerUser = User.Create(
            email: normalizedEmail,
            passwordHash: passwordHash,
            fullName: request.OwnerFullName,
            requireOtp: true
        );

        var rawOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var otpHash = BCrypt.Net.BCrypt.HashPassword(rawOtpCode);
        ownerUser.SetOtpCode(otpHash, DateTime.UtcNow.AddMinutes(OTP_EXPIRATION_MINUTES));

        _dbContext.Users.Add(ownerUser);

        organization.AddMember(ownerUser.Id, TenantRole.OWNER);

        foreach (var freePlan in freePlans)
        {
            _dbContext.TenantSubscriptions.Add(TenantSubscription.CreateFree(organization.Id, freePlan.Id));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _emailService.SendOtpCodeAsync(ownerUser.Email, rawOtpCode);

        return Result.Success(organization.Id);
    }
}