using CraftFlow.Api.Core.Enums;
using CraftFlow.Api.Core.Infrastructure.Notifications;
using CraftFlow.Api.Core.Infrastructure.Notifications.TG;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.Brewery.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.Fermentation.Domain;
using CraftFlow.Api.Modules.ProductionVerticalModules.MeatProcessing.Domain;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Enums.Fermrntation;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Core.BackgroundWorkers;

public class ProductionTimerWorker : BackgroundService
{
    private const int POLLING_INTERVAL_MINUTES = 1;
    private const int MIN_REMAINING_MINUTES_DISPLAY = 1;
    private const string ADMIN_RECIPIENT_KEY = "ADMIN";
    private const string UNKNOWN_RESPONSIBLE_LABEL = "-";
    private const string LOG_ERROR_KEY = "PRODUCTION_TIMER_WORKER_ERROR";

    private readonly IServiceProvider _serviceProvider;
    private readonly INotificationQueue _notificationQueue;
    private readonly ILogger<ProductionTimerWorker> _logger;

    public ProductionTimerWorker(
        IServiceProvider serviceProvider,
        INotificationQueue notificationQueue,
        ILogger<ProductionTimerWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _notificationQueue = notificationQueue;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var now = DateTime.UtcNow;

                var activeCheeseBatches = await dbContext.Set<CheeseBatch>()
                    .IgnoreQueryFilters()
                    .Where(b => b.State == BatchState.IN_PROGRESS
                             && b.NotificationStage != BatchNotificationStage.OVERDUE_ESCALATED)
                    .ToListAsync(stoppingToken);

                var activeFermBatches = await dbContext.Set<FermentationBatch>()
                    .IgnoreQueryFilters()
                    .Where(b => (b.Stage == FermentationStage.ACTIVE_WARM || b.Stage == FermentationStage.COLD_RETARDATION)
                             && b.NotificationStage != BatchNotificationStage.OVERDUE_ESCALATED)
                    .ToListAsync(stoppingToken);

                var activeBrewBatches = await dbContext.Set<BrewBatch>()
                    .IgnoreQueryFilters()
                    .Where(b => (b.Stage == BrewStage.BREWING_AND_PRIMARY || b.Stage == BrewStage.CONDITIONING_COLD)
                             && b.NotificationStage != BatchNotificationStage.OVERDUE_ESCALATED)
                    .ToListAsync(stoppingToken);

                var activeMeatBatches = await dbContext.Set<MeatBatch>()
                    .IgnoreQueryFilters()
                    .Where(b => b.Stage == MeatBatchStage.CURING_SALTING
                             && b.NotificationStage != BatchNotificationStage.OVERDUE_ESCALATED)
                    .ToListAsync(stoppingToken);

                if (activeCheeseBatches.Count > 0 || activeFermBatches.Count > 0 || activeBrewBatches.Count > 0 || activeMeatBatches.Count > 0)
                {
                    var userIds = activeCheeseBatches
                        .Where(b => b.ResponsibleUserId.HasValue)
                        .Select(b => b.ResponsibleUserId!.Value)
                        .Concat(activeFermBatches
                            .Where(b => b.ResponsibleUserId.HasValue)
                            .Select(b => b.ResponsibleUserId!.Value))
                        .Concat(activeBrewBatches
                            .Where(b => b.ResponsibleUserId.HasValue)
                            .Select(b => b.ResponsibleUserId!.Value))
                        .Concat(activeMeatBatches
                            .Where(b => b.ResponsibleUserId.HasValue)
                            .Select(b => b.ResponsibleUserId!.Value))
                        .Distinct()
                        .ToList();

                    var usersMap = await dbContext.Users
                        .AsNoTracking()
                        .IgnoreQueryFilters()
                        .Where(u => userIds.Contains(u.Id))
                        .ToDictionaryAsync(
                            u => u.Id,
                            u => new UserNotifyInfo(
                                u.TelegramChatId != null && u.IsTelegramNotificationsEnabled,
                                u.TelegramLanguageCode,
                                u.Email ?? u.Id.ToString()),
                            stoppingToken);

                    bool hasChanges = false;

                    foreach (var batch in activeCheeseBatches)
                    {
                        usersMap.TryGetValue(batch.ResponsibleUserId ?? Guid.Empty, out var userInfo);
                        var nextStage = await ProcessTimerTickAsync(
                            displayName: batch.Name,
                            startedAtUtc: batch.StartedAt,
                            targetDurationMinutes: batch.TargetDurationMinutes,
                            currentStage: batch.NotificationStage,
                            responsibleUserId: batch.ResponsibleUserId,
                            userInfo: userInfo,
                            nowUtc: now,
                            getCompletedBody: lang => TelegramTemplates.GetCheeseBatchCompleted(batch.Name, batch.TargetDurationMinutes, lang),
                            ct: stoppingToken);

                        if (nextStage.HasValue)
                        {
                            batch.AdvanceNotificationStage(nextStage.Value);
                            hasChanges = true;
                        }
                    }

                    foreach (var batch in activeBrewBatches)
                    {
                        usersMap.TryGetValue(batch.ResponsibleUserId ?? Guid.Empty, out var userInfo);

                        var nextStage = await ProcessTimerTickAsync(
                            displayName: batch.BatchNumber,
                            startedAtUtc: batch.StartedAt,
                            targetDurationMinutes: batch.TargetDurationMinutes,
                            currentStage: batch.NotificationStage,
                            responsibleUserId: batch.ResponsibleUserId,
                            userInfo: userInfo,
                            nowUtc: now,
                            getCompletedBody: lang => TelegramTemplates.GetBrewBatchCompleted(batch.BatchNumber, batch.TargetDurationMinutes, lang),
                            ct: stoppingToken);

                        if (nextStage.HasValue)
                        {
                            batch.AdvanceNotificationStage(nextStage.Value);
                            hasChanges = true;
                        }
                    }

                    foreach (var batch in activeFermBatches)
                    {
                        usersMap.TryGetValue(batch.ResponsibleUserId ?? Guid.Empty, out var userInfo);

                        var nextStage = await ProcessTimerTickAsync(
                            displayName: batch.BatchNumber,
                            startedAtUtc: batch.StartedAt,
                            targetDurationMinutes: batch.TargetDurationMinutes,
                            currentStage: batch.NotificationStage,
                            responsibleUserId: batch.ResponsibleUserId,
                            userInfo: userInfo,
                            nowUtc: now,
                            getCompletedBody: lang => TelegramTemplates.GetFermentationCompleted(batch.BatchNumber, batch.TargetDurationMinutes, lang),
                            ct: stoppingToken);

                        if (nextStage.HasValue)
                        {
                            batch.AdvanceNotificationStage(nextStage.Value);
                            hasChanges = true;
                        }
                    }

                    foreach (var batch in activeMeatBatches)
                    {
                        usersMap.TryGetValue(batch.ResponsibleUserId ?? Guid.Empty, out var userInfo);

                        var nextStage = await ProcessTimerTickAsync(
                            displayName: batch.BatchNumber,
                            startedAtUtc: batch.StartedAt,
                            targetDurationMinutes: batch.TargetDurationMinutes,
                            currentStage: batch.NotificationStage,
                            responsibleUserId: batch.ResponsibleUserId,
                            userInfo: userInfo,
                            nowUtc: now,
                            getCompletedBody: lang => TelegramTemplates.GetMeatBatchCompleted(batch.BatchNumber, batch.TargetDurationMinutes, lang),
                            ct: stoppingToken);

                        if (nextStage.HasValue)
                        {
                            batch.AdvanceNotificationStage(nextStage.Value);
                            hasChanges = true;
                        }
                    }

                    if (hasChanges)
                    {
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, LOG_ERROR_KEY);
            }

            await Task.Delay(TimeSpan.FromMinutes(POLLING_INTERVAL_MINUTES), stoppingToken);
        }
    }

    private async Task<BatchNotificationStage?> ProcessTimerTickAsync(
        string displayName,
        DateTime startedAtUtc,
        int targetDurationMinutes,
        BatchNotificationStage currentStage,
        Guid? responsibleUserId,
        UserNotifyInfo? userInfo,
        DateTime nowUtc,
        Func<string?, string> getCompletedBody,
        CancellationToken ct)
    {
        var endTimeUtc = startedAtUtc.AddMinutes(targetDurationMinutes);
        var minutesRemaining = (endTimeUtc - nowUtc).TotalMinutes;
        var overdueMinutes = (int)Math.Floor(-minutesRemaining);
        var canNotifyUser = responsibleUserId.HasValue && userInfo is { CanNotify: true };

        if (overdueMinutes >= TelegramBotConstants.OVERDUE_ESCALATION_MINUTES
            && currentStage < BatchNotificationStage.OVERDUE_ESCALATED)
        {
            var responsibleLabel = userInfo?.DisplayName ?? UNKNOWN_RESPONSIBLE_LABEL;
            var adminBody = TelegramTemplates.GetAdminOverdueEscalation(displayName, overdueMinutes, responsibleLabel);

            await _notificationQueue.QueueNotificationAsync(
                new NotificationJob(NotificationType.TELEGRAM, ADMIN_RECIPIENT_KEY, string.Empty, adminBody),
                ct);

            return BatchNotificationStage.OVERDUE_ESCALATED;
        }

        if (overdueMinutes >= TelegramBotConstants.OVERDUE_REMINDER_MINUTES
            && currentStage < BatchNotificationStage.OVERDUE_REMINDER_SENT)
        {
            if (canNotifyUser)
            {
                var body = TelegramTemplates.GetCheeseBatchOverdueReminder(displayName, overdueMinutes, userInfo!.Lang);

                await _notificationQueue.QueueNotificationAsync(
                    new NotificationJob(NotificationType.TELEGRAM, responsibleUserId!.Value.ToString(), string.Empty, body),
                    ct);
            }

            return BatchNotificationStage.OVERDUE_REMINDER_SENT;
        }

        if (minutesRemaining <= 0 && currentStage < BatchNotificationStage.COMPLETED_SENT)
        {
            if (canNotifyUser)
            {
                var body = getCompletedBody(userInfo!.Lang);

                await _notificationQueue.QueueNotificationAsync(
                    new NotificationJob(NotificationType.TELEGRAM, responsibleUserId!.Value.ToString(), string.Empty, body),
                    ct);
            }

            return BatchNotificationStage.COMPLETED_SENT;
        }

        var preFinalMinutes = GetPreFinalWarningMinutes(targetDurationMinutes);
        if (minutesRemaining > 0
            && minutesRemaining <= preFinalMinutes
            && currentStage < BatchNotificationStage.PRE_FINAL_SENT)
        {
            if (canNotifyUser)
            {
                var minutesLeft = Math.Max(MIN_REMAINING_MINUTES_DISPLAY, (int)Math.Ceiling(minutesRemaining));
                var body = TelegramTemplates.GetCheeseBatchPreCompletionWarning(displayName, minutesLeft, userInfo!.Lang);

                await _notificationQueue.QueueNotificationAsync(
                    new NotificationJob(NotificationType.TELEGRAM, responsibleUserId!.Value.ToString(), string.Empty, body),
                    ct);
            }

            return BatchNotificationStage.PRE_FINAL_SENT;
        }

        if (targetDurationMinutes > TelegramBotConstants.LONG_BATCH_MIN_MINUTES
            && minutesRemaining > preFinalMinutes
            && minutesRemaining <= TelegramBotConstants.PRE_WARN_LONG_DAY_MINUTES
            && currentStage < BatchNotificationStage.PRE_24H_SENT)
        {
            if (canNotifyUser)
            {
                var minutesLeft = Math.Max(MIN_REMAINING_MINUTES_DISPLAY, (int)Math.Ceiling(minutesRemaining));
                var body = TelegramTemplates.GetCheeseBatchPreCompletionWarning(displayName, minutesLeft, userInfo!.Lang);

                await _notificationQueue.QueueNotificationAsync(
                    new NotificationJob(NotificationType.TELEGRAM, responsibleUserId!.Value.ToString(), string.Empty, body),
                    ct);
            }

            return BatchNotificationStage.PRE_24H_SENT;
        }

        return null;
    }

    private static int GetPreFinalWarningMinutes(int targetDurationMinutes)
    {
        if (targetDurationMinutes < TelegramBotConstants.SHORT_BATCH_MAX_MINUTES)
            return TelegramBotConstants.PRE_WARN_SHORT_MINUTES;

        if (targetDurationMinutes > TelegramBotConstants.LONG_BATCH_MIN_MINUTES)
            return TelegramBotConstants.PRE_WARN_LONG_FINAL_MINUTES;

        return TelegramBotConstants.PRE_WARN_MEDIUM_MINUTES;
    }

    private sealed record UserNotifyInfo(bool CanNotify, string? Lang, string DisplayName);
}