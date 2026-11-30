using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Result;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.SyncTelegramUsername;

public sealed class SyncTelegramUsernameHandler : IRequestHandler<SyncTelegramUsernameCommand, Result>
{
    private readonly AppDbContext _dbContext;

    public SyncTelegramUsernameHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(SyncTelegramUsernameCommand request, CancellationToken cancellationToken)
    {
        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, cancellationToken);

        if (user == null)
        {
            return Result.Success();
        }

        var normalized = string.IsNullOrWhiteSpace(request.Username)
            ? null
            : request.Username.Trim().TrimStart('@');

        if (user.TelegramUsername != normalized)
        {
            user.UpdateTelegramUsername(normalized);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}