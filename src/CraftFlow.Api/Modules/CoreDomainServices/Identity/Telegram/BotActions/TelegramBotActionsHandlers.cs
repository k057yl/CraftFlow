using CraftFlow.Api.Core.Infrastructure.Notifications.TG;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.CoreDomainServices.Inventory.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Events;
using CraftFlow.SharedKernel.Enums.Fermrntation;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Inventory;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;

namespace CraftFlow.Api.Modules.CoreDomainServices.Identity.Telegram.BotActions;

public sealed class TelegramBotActionsHandlers :
    IRequestHandler<ToggleTelegramMuteCommand, string>,
    IRequestHandler<GetTelegramStatusQuery, string>,
    IRequestHandler<CompleteBatchFromTelegramCommand, string>,
    IRequestHandler<ExtendBatchFromTelegramCommand, string>,
    IRequestHandler<CompleteFermentationFromTelegramCommand, string>,
    IRequestHandler<MoveFermentationToColdFromTelegramCommand, string>,
    IRequestHandler<ExtendFermentationFromTelegramCommand, string>
{
    private const int DEFAULT_UNITS_COUNT = 1;

    private readonly AppDbContext _dbContext;
    private readonly IPublisher _publisher;

    public TelegramBotActionsHandlers(AppDbContext dbContext, IPublisher publisher)
    {
        _dbContext = dbContext;
        _publisher = publisher;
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
            return lang?.StartsWith("uk", StringComparison.OrdinalIgnoreCase) == true
                ? "📭 Активних партій у цеху зараз немає."
                : lang?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true
                    ? "📭 No active batches in production right now."
                    : "📭 Активных партий в цеху сейчас нет.";
        }

        var sb = new StringBuilder();
        sb.AppendLine(lang?.StartsWith("uk", StringComparison.OrdinalIgnoreCase) == true
            ? "📊 <b>Активні партії в цеху:</b>"
            : lang?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true
                ? "📊 <b>Active production batches:</b>"
                : "📊 <b>Активные партии в цеху:</b>");

        foreach (var b in cheeseBatches)
        {
            var endUtc = b.StartedAt.AddMinutes(b.TargetDurationMinutes);
            var diffMinutes = (int)Math.Round((endUtc - now).TotalMinutes);
            var safeName = WebUtility.HtmlEncode(b.Name);

            var statusText = diffMinutes >= 0
                ? $"⏳ {TelegramTemplates.FormatMinutes(diffMinutes, lang)}"
                : $"🚨 +{TelegramTemplates.FormatMinutes(-diffMinutes, lang)}";

            sb.AppendLine($"• 🧀 <code>{safeName}</code> — {statusText}");
        }

        foreach (var f in fermentationBatches)
        {
            var endUtc = f.StartedAt.AddMinutes(f.TargetDurationMinutes);
            var diffMinutes = (int)Math.Round((endUtc - now).TotalMinutes);
            var safeName = WebUtility.HtmlEncode(f.BatchNumber);

            var statusText = diffMinutes >= 0
                ? $"⏳ {TelegramTemplates.FormatMinutes(diffMinutes, lang)}"
                : $"🚨 +{TelegramTemplates.FormatMinutes(-diffMinutes, lang)}";

            sb.AppendLine($"• 🫙 <code>{safeName}</code> — {statusText}");
        }

        return sb.ToString();
    }

    public async Task<string> Handle(CompleteBatchFromTelegramCommand request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, ct);

        if (user is null)
            return TelegramTemplates.GetUnlinkedUser(request.FallbackLang);

        var lang = user.TelegramLanguageCode ?? request.FallbackLang;
        var tenantIds = await GetActiveTenantIdsAsync(user.Id, ct);

        var batch = await _dbContext.CheeseBatches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.Id == request.BatchId && tenantIds.Contains(b.TenantId), ct);

        if (batch is null || batch.State != BatchState.IN_PROGRESS)
            return TelegramTemplates.GetCallbackBatchNotAvailable(lang);

        if (batch.EquipmentLocationId != Guid.Empty)
        {
            var equipmentLocation = await _dbContext.StorageLocations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(l => l.Id == batch.EquipmentLocationId, ct);

            equipmentLocation?.ReleaseFromProduction();
        }

        batch.Complete(
            actualOutputQuantity: batch.PlannedOutputQuantity,
            unitsCount: DEFAULT_UNITS_COUNT,
            overheadPercentage: null,
            headWeights: null);

        await _publisher.Publish(
            new CheeseBatchCompletedEvent(
                batch.Id,
                batch.RecipeId,
                batch.DestinationWarehouseId,
                batch.ActualOutputQuantity,
                DEFAULT_UNITS_COUNT,
                null,
                null),
            ct);

        await _dbContext.SaveChangesAsync(ct);

        return TelegramTemplates.GetCallbackBatchCompleted(batch.Name, batch.ActualOutputQuantity, lang);
    }

    public async Task<string> Handle(ExtendBatchFromTelegramCommand request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, ct);

        if (user is null)
            return TelegramTemplates.GetUnlinkedUser(request.FallbackLang);

        var lang = user.TelegramLanguageCode ?? request.FallbackLang;
        var tenantIds = await GetActiveTenantIdsAsync(user.Id, ct);

        var batch = await _dbContext.CheeseBatches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.Id == request.BatchId && tenantIds.Contains(b.TenantId), ct);

        if (batch is null || batch.State != BatchState.IN_PROGRESS)
            return TelegramTemplates.GetCallbackBatchNotAvailable(lang);

        var preFinalThreshold = GetPreFinalThreshold(batch.TargetDurationMinutes);
        batch.ExtendDuration(request.AdditionalMinutes, preFinalThreshold, TelegramBotConstants.PRE_WARN_LONG_DAY_MINUTES);
        await _dbContext.SaveChangesAsync(ct);

        var newEndUtc = batch.StartedAt.AddMinutes(batch.TargetDurationMinutes);
        return TelegramTemplates.GetCallbackBatchExtended(batch.Name, request.AdditionalMinutes, newEndUtc, lang);
    }

    public async Task<string> Handle(CompleteFermentationFromTelegramCommand request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, ct);

        if (user is null)
            return TelegramTemplates.GetUnlinkedUser(request.FallbackLang);

        var lang = user.TelegramLanguageCode ?? request.FallbackLang;
        var tenantIds = await GetActiveTenantIdsAsync(user.Id, ct);

        var batch = await _dbContext.FermentationBatches
            .IgnoreQueryFilters()
            .Include(b => b.ConsumedIngredients)
            .FirstOrDefaultAsync(b => b.Id == request.BatchId && tenantIds.Contains(b.TenantId), ct);

        if (batch is null || batch.Stage is FermentationStage.COMPLETED or FermentationStage.DISCARDED)
            return TelegramTemplates.GetCallbackBatchNotAvailable(lang);

        if (batch.EquipmentLocationId != Guid.Empty)
        {
            var equipmentLocation = await _dbContext.StorageLocations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(l => l.Id == batch.EquipmentLocationId, ct);

            equipmentLocation?.ReleaseFromProduction();
        }

        var totalOutput = batch.SubstrateWeightKg;
        batch.Complete(totalOutput, DEFAULT_UNITS_COUNT, null, null);

        var product = await _dbContext.Products
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == batch.TargetProductId, ct);

        if (product != null && totalOutput > 0)
        {
            var lotIds = batch.ConsumedIngredients.Select(ci => ci.StockLotId).Distinct().ToList();
            var lotPrices = await _dbContext.StockLots
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(sl => lotIds.Contains(sl.Id))
                .ToDictionaryAsync(sl => sl.Id, sl => sl.UnitPrice, ct);

            var totalRawCost = batch.ConsumedIngredients
                .Sum(ci => ci.Quantity * lotPrices.GetValueOrDefault(ci.StockLotId, 0m));

            var unitCost = totalRawCost / totalOutput;

            var finishedStockLot = StockLot.Create(
                tenantId: batch.TenantId,
                warehouseId: batch.DestinationWarehouseId,
                itemId: batch.TargetProductId,
                unitOfMeasureId: product.UnitOfMeasureId,
                initialQuantity: totalOutput,
                unitsCount: DEFAULT_UNITS_COUNT,
                unitPrice: unitCost,
                batchNumber: batch.BatchNumber,
                productionBatchId: null);

            finishedStockLot.PopulateItemsEvenly(DEFAULT_UNITS_COUNT, totalOutput, batch.BatchNumber);
            await _dbContext.StockLots.AddAsync(finishedStockLot, ct);
        }

        await _dbContext.SaveChangesAsync(ct);

        return TelegramTemplates.GetCallbackFermentationCompleted(batch.BatchNumber, totalOutput, lang);
    }

    public async Task<string> Handle(MoveFermentationToColdFromTelegramCommand request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, ct);

        if (user is null)
            return TelegramTemplates.GetUnlinkedUser(request.FallbackLang);

        var lang = user.TelegramLanguageCode ?? request.FallbackLang;
        var tenantIds = await GetActiveTenantIdsAsync(user.Id, ct);

        var batch = await _dbContext.FermentationBatches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.Id == request.BatchId && tenantIds.Contains(b.TenantId), ct);

        if (batch is null || batch.Stage != FermentationStage.ACTIVE_WARM)
            return TelegramTemplates.GetCallbackBatchNotAvailable(lang);

        batch.MoveToColdStorage();
        await _dbContext.SaveChangesAsync(ct);

        return TelegramTemplates.GetCallbackFermentationMovedToCold(batch.BatchNumber, lang);
    }

    public async Task<string> Handle(ExtendFermentationFromTelegramCommand request, CancellationToken ct)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TelegramChatId == request.ChatId, ct);

        if (user is null)
            return TelegramTemplates.GetUnlinkedUser(request.FallbackLang);

        var lang = user.TelegramLanguageCode ?? request.FallbackLang;
        var tenantIds = await GetActiveTenantIdsAsync(user.Id, ct);

        var batch = await _dbContext.FermentationBatches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.Id == request.BatchId && tenantIds.Contains(b.TenantId), ct);

        if (batch is null || batch.Stage is FermentationStage.COMPLETED or FermentationStage.DISCARDED)
            return TelegramTemplates.GetCallbackBatchNotAvailable(lang);

        var preFinalThreshold = GetPreFinalThreshold(batch.TargetDurationMinutes);
        batch.ExtendDuration(request.AdditionalMinutes, preFinalThreshold, TelegramBotConstants.PRE_WARN_LONG_DAY_MINUTES);
        await _dbContext.SaveChangesAsync(ct);

        var newEndUtc = batch.StartedAt.AddMinutes(batch.TargetDurationMinutes);
        return TelegramTemplates.GetCallbackBatchExtended(batch.BatchNumber, request.AdditionalMinutes, newEndUtc, lang);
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

    private static int GetPreFinalThreshold(int targetDurationMinutes)
    {
        if (targetDurationMinutes < TelegramBotConstants.SHORT_BATCH_MAX_MINUTES)
            return TelegramBotConstants.PRE_WARN_SHORT_MINUTES;

        if (targetDurationMinutes > TelegramBotConstants.LONG_BATCH_MIN_MINUTES)
            return TelegramBotConstants.PRE_WARN_LONG_FINAL_MINUTES;

        return TelegramBotConstants.PRE_WARN_MEDIUM_MINUTES;
    }
}