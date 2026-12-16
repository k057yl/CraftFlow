using CraftFlow.Api.Core.Infrastructure.Notifications.TG;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.SharedKernel.Enums.Fermrntation;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Inventory;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;

namespace CraftFlow.Api.Modules.CoreDomainServices.Telegram.BotActions;

public sealed class TelegramBotActionsHandlers :
    IRequestHandler<ToggleTelegramMuteCommand, string>,
    IRequestHandler<GetTelegramStatusQuery, string>
{
    private const string LANG_UK = "uk";
    private const string LANG_EN = "en";

    private const string MSG_EMPTY_UK = "📭 Активних партій у цеху зараз немає.";
    private const string MSG_EMPTY_EN = "📭 No active batches in production right now.";
    private const string MSG_EMPTY_RU = "📭 Активных партий в цеху сейчас нет.";

    private const string HEADER_ACTIVE_UK = "📊 <b>Активні партії в цеху:</b>";
    private const string HEADER_ACTIVE_EN = "📊 <b>Active production batches:</b>";
    private const string HEADER_ACTIVE_RU = "📊 <b>Активные партии в цеху:</b>";

    private const string ICON_CHEESE = "🧀";
    private const string ICON_FERMENTATION = "🫙";
    private const string ICON_TIMER = "⏳";
    private const string ICON_OVERDUE = "🚨";

    private readonly AppDbContext _dbContext;

    public TelegramBotActionsHandlers(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> Handle(ToggleTelegramMuteCommand request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, ct);

        if (user is null)
            return TelegramTemplates.GetUnlinkedUser(request.FallbackLang);

        var lang = user.TelegramLanguageCode ?? request.FallbackLang;
        user.SetTelegramNotifications(!request.Mute);
        await _dbContext.SaveChangesAsync(ct);

        return request.Mute
            ? TelegramTemplates.GetNotificationsMuted(lang)
            : TelegramTemplates.GetNotificationsUnmuted(lang);
    }

    public async Task<string> Handle(GetTelegramStatusQuery request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, ct);

        if (user is null)
            return TelegramTemplates.GetUnlinkedUser(request.FallbackLang);

        var lang = user.TelegramLanguageCode ?? request.FallbackLang;
        var tenantIds = await GetActiveTenantIdsAsync(user.Id, ct);

        if (tenantIds.Count == 0)
            return TelegramTemplates.GetCallbackBatchNotAvailable(lang);

        var now = DateTime.UtcNow;

        var cheeseBatches = await _dbContext.CheeseBatches
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(b => tenantIds.Contains(b.TenantId) && b.State == BatchState.IN_PROGRESS)
            .OrderBy(b => b.StartedAt)
            .ToListAsync(ct);

        var fermentationBatches = await _dbContext.FermentationBatches
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(b => tenantIds.Contains(b.TenantId)
                     && (b.Stage == FermentationStage.ACTIVE_WARM || b.Stage == FermentationStage.COLD_RETARDATION))
            .OrderBy(b => b.StartedAt)
            .ToListAsync(ct);

        if (cheeseBatches.Count == 0 && fermentationBatches.Count == 0)
        {
            return IsLang(lang, LANG_UK) ? MSG_EMPTY_UK
                 : IsLang(lang, LANG_EN) ? MSG_EMPTY_EN
                 : MSG_EMPTY_RU;
        }

        var sb = new StringBuilder();
        sb.AppendLine(IsLang(lang, LANG_UK) ? HEADER_ACTIVE_UK
                    : IsLang(lang, LANG_EN) ? HEADER_ACTIVE_EN
                    : HEADER_ACTIVE_RU);

        foreach (var b in cheeseBatches)
        {
            var endUtc = b.StartedAt.AddMinutes(b.TargetDurationMinutes);
            var diffMinutes = (int)Math.Round((endUtc - now).TotalMinutes);
            var safeName = WebUtility.HtmlEncode(b.Name);

            var statusText = diffMinutes >= 0
                ? $"{ICON_TIMER} {TelegramTemplates.FormatMinutes(diffMinutes, lang)}"
                : $"{ICON_OVERDUE} +{TelegramTemplates.FormatMinutes(-diffMinutes, lang)}";

            sb.AppendLine($"• {ICON_CHEESE} <code>{safeName}</code> — {statusText}");
        }

        foreach (var f in fermentationBatches)
        {
            var endUtc = f.StartedAt.AddMinutes(f.TargetDurationMinutes);
            var diffMinutes = (int)Math.Round((endUtc - now).TotalMinutes);
            var safeName = WebUtility.HtmlEncode(f.BatchNumber);

            var statusText = diffMinutes >= 0
                ? $"{ICON_TIMER} {TelegramTemplates.FormatMinutes(diffMinutes, lang)}"
                : $"{ICON_OVERDUE} +{TelegramTemplates.FormatMinutes(-diffMinutes, lang)}";

            sb.AppendLine($"• {ICON_FERMENTATION} <code>{safeName}</code> — {statusText}");
        }

        return sb.ToString();
    }

    private Task<List<Guid>> GetActiveTenantIdsAsync(Guid userId, CancellationToken ct)
    {
        return _dbContext.OrganizationMembers
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(m => m.UserId == userId && m.Status == MemberStatus.ACTIVE)
            .Select(m => m.TenantId)
            .Distinct()
            .ToListAsync(ct);
    }

    private static bool IsLang(string? lang, string prefix) =>
        lang?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true;
}