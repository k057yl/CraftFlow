using CraftFlow.Api.Core.MultiTenancy;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Dtos.Identity.TG;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.Account;

public sealed class TelegramAccountHandler :
    IRequestHandler<GetTelegramStatusQuery, Result<TelegramStatusDto>>,
    IRequestHandler<UnlinkTelegramCommand, Result>,
    IRequestHandler<ToggleTelegramNotificationsCommand, Result>
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public TelegramAccountHandler(AppDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<TelegramStatusDto>> Handle(GetTelegramStatusQuery request, CancellationToken cancellationToken)
    {
        if (_tenantContext.UserId == Guid.Empty)
        {
            return Result.Failure<TelegramStatusDto>(Error.Unauthorized(ErrorCodes.Auth.UNAUTHORIZED));
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == _tenantContext.UserId, cancellationToken);

        if (user == null)
        {
            return Result.Failure<TelegramStatusDto>(Error.NotFound(ErrorCodes.Auth.USER_NOT_FOUND));
        }

        return Result.Success(new TelegramStatusDto(
            user.TelegramChatId.HasValue,
            user.TelegramUsername,
            user.TelegramLinkedAtUtc,
            user.IsTelegramNotificationsEnabled
        ));
    }

    public async Task<Result> Handle(UnlinkTelegramCommand request, CancellationToken cancellationToken)
    {
        if (_tenantContext.UserId == Guid.Empty)
        {
            return Result.Failure(Error.Unauthorized(ErrorCodes.Auth.UNAUTHORIZED));
        }

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == _tenantContext.UserId, cancellationToken);

        if (user == null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Auth.USER_NOT_FOUND));
        }

        user.UnlinkTelegram();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> Handle(ToggleTelegramNotificationsCommand request, CancellationToken cancellationToken)
    {
        if (_tenantContext.UserId == Guid.Empty)
        {
            return Result.Failure(Error.Unauthorized(ErrorCodes.Auth.UNAUTHORIZED));
        }

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == _tenantContext.UserId, cancellationToken);

        if (user == null)
        {
            return Result.Failure(Error.NotFound(ErrorCodes.Auth.USER_NOT_FOUND));
        }

        user.SetTelegramNotifications(request.IsEnabled);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}