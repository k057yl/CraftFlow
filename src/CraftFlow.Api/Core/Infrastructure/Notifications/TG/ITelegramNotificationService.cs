namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public interface ITelegramNotificationService
{
    Task SendAdminNotificationAsync(string message, CancellationToken cancellationToken = default);
    Task<bool> SendUserNotificationAsync(Guid userId, string message, CancellationToken cancellationToken = default);
    Task<bool> SendMessageAsync(long chatId, string message, CancellationToken cancellationToken = default);
}