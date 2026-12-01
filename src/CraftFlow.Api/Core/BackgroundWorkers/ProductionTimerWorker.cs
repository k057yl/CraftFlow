using CraftFlow.Api.Core.Enums;
using CraftFlow.Api.Core.Infrastructure.Notifications;
using CraftFlow.Api.Core.Infrastructure.Notifications.TG;
using CraftFlow.Api.Core.Persistence;
using CraftFlow.Api.Modules.ProductionVerticalModules.CheeseMaking.Domain;
using CraftFlow.SharedKernel.Enums.Inventory;
using Microsoft.EntityFrameworkCore;

namespace CraftFlow.Api.Core.BackgroundWorkers;

public class ProductionTimerWorker : BackgroundService
{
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

                var activeBatches = await dbContext.Set<CheeseBatch>()
                    .IgnoreQueryFilters()
                    .Where(b => b.State == BatchState.IN_PROGRESS
                             && (!b.IsTelegramNotified || !b.IsPreCompletionNotified))
                    .ToListAsync(stoppingToken);

                if (activeBatches.Count > 0)
                {
                    var recipeIds = activeBatches.Select(b => b.RecipeId).Distinct().ToList();
                    var reminderMap = await dbContext.Recipes
                        .AsNoTracking()
                        .IgnoreQueryFilters()
                        .Where(r => recipeIds.Contains(r.Id))
                        .ToDictionaryAsync(r => r.Id, r => r.ReminderMinutesBeforeEnd, stoppingToken);

                    var userIds = activeBatches
                        .Where(b => b.ResponsibleUserId.HasValue)
                        .Select(b => b.ResponsibleUserId!.Value)
                        .Distinct()
                        .ToList();

                    var usersMap = await dbContext.Users
                        .AsNoTracking()
                        .IgnoreQueryFilters()
                        .Where(u => userIds.Contains(u.Id) && u.TelegramChatId != null && u.IsTelegramNotificationsEnabled)
                        .ToDictionaryAsync(u => u.Id, u => u.TelegramLanguageCode, stoppingToken);

                    bool hasChanges = false;

                    foreach (var batch in activeBatches)
                    {
                        var endTimeUtc = batch.StartedAt.AddMinutes(batch.TargetDurationMinutes);
                        var reminderMinutes = reminderMap.GetValueOrDefault(batch.RecipeId, 15);
                        var isOverdue = endTimeUtc <= now;

                        var isPreWarningDue = !isOverdue
                                              && !batch.IsPreCompletionNotified
                                              && reminderMinutes > 0
                                              && batch.TargetDurationMinutes > reminderMinutes
                                              && endTimeUtc.AddMinutes(-reminderMinutes) <= now;

                        if (isOverdue && !batch.IsTelegramNotified)
                        {
                            if (batch.ResponsibleUserId.HasValue && usersMap.TryGetValue(batch.ResponsibleUserId.Value, out var lang))
                            {
                                var body = TelegramTemplates.GetCheeseBatchCompleted(batch.Name, batch.TargetDurationMinutes, lang);
                                await _notificationQueue.QueueNotificationAsync(
                                    new NotificationJob(NotificationType.TELEGRAM, batch.ResponsibleUserId.Value.ToString(), string.Empty, body),
                                    stoppingToken);
                            }

                            batch.MarkPreCompletionNotified();
                            batch.MarkTelegramNotified();
                            hasChanges = true;
                        }
                        else if (isPreWarningDue)
                        {
                            if (batch.ResponsibleUserId.HasValue && usersMap.TryGetValue(batch.ResponsibleUserId.Value, out var lang))
                            {
                                var minutesLeft = Math.Max(1, (int)Math.Ceiling((endTimeUtc - now).TotalMinutes));
                                var body = TelegramTemplates.GetCheeseBatchPreCompletionWarning(batch.Name, minutesLeft, lang);
                                await _notificationQueue.QueueNotificationAsync(
                                    new NotificationJob(NotificationType.TELEGRAM, batch.ResponsibleUserId.Value.ToString(), string.Empty, body),
                                    stoppingToken);
                            }

                            batch.MarkPreCompletionNotified();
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
                _logger.LogError(ex, "PRODUCTION_TIMER_WORKER_ERROR");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}