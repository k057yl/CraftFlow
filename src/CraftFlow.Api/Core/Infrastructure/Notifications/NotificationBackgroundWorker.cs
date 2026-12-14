using CraftFlow.Api.Core.Enums;
using CraftFlow.Api.Core.Infrastructure.Notifications.Email;
using CraftFlow.Api.Core.Infrastructure.Notifications.TG;

namespace CraftFlow.Api.Core.Infrastructure.Notifications;

public sealed class NotificationBackgroundWorker : BackgroundService
{
    private readonly INotificationQueue _queue;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<NotificationBackgroundWorker> _logger;

    public NotificationBackgroundWorker(
        INotificationQueue queue,
        IServiceProvider serviceProvider,
        ILogger<NotificationBackgroundWorker> logger)
    {
        _queue = queue;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();

                if (job.Type == NotificationType.EMAIL)
                {
                    var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    await emailService.SendEmailAsync(job.Recipient, job.Subject, job.Body);
                }
                else if (job.Type == NotificationType.TELEGRAM)
                {
                    var telegramService = scope.ServiceProvider.GetRequiredService<ITelegramNotificationService>();

                    if (Guid.TryParse(job.Recipient, out var userId))
                    {
                        await telegramService.SendUserNotificationAsync(userId, job.Body, job.Buttons, stoppingToken);
                    }
                    else
                    {
                        await telegramService.SendAdminNotificationAsync(job.Body, stoppingToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FAILED_BACKGROUND_NOTIFICATION: Type={Type}, Recipient={Recipient}", job.Type, job.Recipient);
            }
        }
    }
}