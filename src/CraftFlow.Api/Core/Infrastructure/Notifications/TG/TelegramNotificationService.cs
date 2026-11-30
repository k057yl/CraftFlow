using CraftFlow.Api.Core.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace CraftFlow.Api.Core.Infrastructure.Notifications.TG;

public class TelegramNotificationService : ITelegramNotificationService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelegramNotificationService> _logger;

    public TelegramNotificationService(
        HttpClient httpClient,
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<TelegramNotificationService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task SendAdminNotificationAsync(string message, CancellationToken cancellationToken = default)
    {
        var chatIdRaw = _configuration["Telegram:AdminChatId"];
        if (!long.TryParse(chatIdRaw, out var chatId))
        {
            _logger.LogWarning("Telegram AdminChatId не настроен или имеет неверный формат.");
            return;
        }

        await SendMessageAsync(chatId, message, cancellationToken);
    }

    public async Task<bool> SendUserNotificationAsync(Guid userId, string message, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(u => u.Id == userId)
            .Select(u => new { u.TelegramChatId, u.IsTelegramNotificationsEnabled })
            .FirstOrDefaultAsync(cancellationToken);

        if (user?.TelegramChatId == null || !user.IsTelegramNotificationsEnabled)
        {
            return false;
        }

        return await SendMessageAsync(user.TelegramChatId.Value, message, cancellationToken);
    }

    public async Task<bool> SendMessageAsync(long chatId, string message, CancellationToken cancellationToken = default)
    {
        var botToken = _configuration["Telegram:BotToken"];
        if (string.IsNullOrWhiteSpace(botToken))
        {
            _logger.LogWarning("Telegram BotToken не настроен.");
            return false;
        }

        var url = $"https://api.telegram.org/bot{botToken}/sendMessage";

        var payload = new
        {
            chat_id = chatId,
            text = message,
            parse_mode = "HTML"
        };

        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.PostAsync(url, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Ошибка отправки сообщения в Telegram (ChatId: {ChatId}): {Error}", chatId, errorResponse);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Сбой при отправке сообщения в Telegram (ChatId: {ChatId}).", chatId);
            return false;
        }
    }
}