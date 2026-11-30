using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Identity.TG;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.GenerateTelegramLink;

public sealed class GenerateTelegramLinkHandler : IRequestHandler<GenerateTelegramLinkCommand, Result<TelegramLinkResponseDto>>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IConfiguration _configuration;

    public GenerateTelegramLinkHandler(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _configuration = configuration;
    }

    public async Task<Result<TelegramLinkResponseDto>> Handle(GenerateTelegramLinkCommand request, CancellationToken cancellationToken)
    {
        if (_tenantContext.UserId == Guid.Empty)
        {
            return Result.Failure<TelegramLinkResponseDto>(Error.Unauthorized(ErrorCodes.Auth.UNAUTHORIZED));
        }

        var botUsername = _configuration["Telegram:BotUsername"]?.Trim().TrimStart('@');
        if (string.IsNullOrWhiteSpace(botUsername))
        {
            return Result.Failure<TelegramLinkResponseDto>(Error.Failure("TELEGRAM.BOT_NOT_CONFIGURED"));
        }

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == _tenantContext.UserId, cancellationToken);

        if (user == null)
        {
            return Result.Failure<TelegramLinkResponseDto>(Error.NotFound(ErrorCodes.Auth.USER_NOT_FOUND));
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(15);

        user.SetTelegramLinkToken(token, expiresAtUtc);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var url = $"https://t.me/{botUsername}?start={token}";
        return Result.Success(new TelegramLinkResponseDto(url, expiresAtUtc));
    }
}