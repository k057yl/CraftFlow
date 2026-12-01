using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.ConnectTelegram;

public sealed class ConnectTelegramHandler : IRequestHandler<ConnectTelegramCommand, Result<bool>>
{
    private readonly AppDbContext _dbContext;

    public ConnectTelegramHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<bool>> Handle(ConnectTelegramCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return Result.Success(false);
        }

        var now = DateTime.UtcNow;
        var normalizedToken = request.Token.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u =>
                u.TelegramLinkToken == normalizedToken &&
                u.TelegramLinkTokenExpiresAtUtc != null &&
                u.TelegramLinkTokenExpiresAtUtc > now,
                cancellationToken);

        if (user == null)
        {
            return Result.Success(false);
        }

        var previousOwner = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId && u.Id != user.Id, cancellationToken);

        if (previousOwner != null)
        {
            previousOwner.UnlinkTelegram();
        }

        user.LinkTelegram(request.ChatId, request.Username, request.LanguageCode);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(true);
    }
}